using Appointment.Api.Features.Shared;
using Appointment.Api.Infrastructure;
using Appointment.Api.Infrastructure.Repositories;
using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Microsoft.EntityFrameworkCore;
using RedLockNet;
using StackExchange.Redis;
using System.Data;

namespace Appointment.Api.Features.RescheduleAppointment;

/// <summary>Reschedules under the same doctor-level Redis lock used by new bookings.</summary>
public sealed class RescheduleAppointmentHandler : IRequestHandler<RescheduleAppointmentCommand>
{
    private readonly IAppointmentRepository _repo;
    private readonly AppointmentDbContext _db;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly IDistributedLockFactory _lockFactory;
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RescheduleAppointmentHandler> _log;

    public RescheduleAppointmentHandler(
        IAppointmentRepository repo,
        AppointmentDbContext db,
        IUnitOfWork uow,
        IClock clock,
        IDistributedLockFactory lockFactory,
        IConnectionMultiplexer redis,
        ILogger<RescheduleAppointmentHandler> log)
    {
        (_repo, _db, _uow, _clock, _lockFactory, _redis, _log) =
            (repo, db, uow, clock, lockFactory, redis, log);
    }


    public async Task Handle(RescheduleAppointmentCommand cmd, CancellationToken ct)
    {
        var existing = await _repo.GetByIdAsync(cmd.AppointmentId, ct)
            ?? throw new NotFoundException("Appointment", cmd.AppointmentId);

        if (!_redis.IsConnected)
            throw new RedisLockUnavailableException(
                "Rescheduling is temporarily unavailable because Redis is offline.");

        var resource = $"medicare:appointment:doctor:{existing.DoctorId:N}";

        try
        {
            await using var handle = await _lockFactory.CreateLockAsync(
                resource,
                TimeSpan.FromSeconds(30),
                TimeSpan.FromSeconds(5),
                TimeSpan.FromMilliseconds(200));

            if (!handle.IsAcquired)
            {
                if (!_redis.IsConnected)
                    throw new RedisLockUnavailableException(
                        "Redis became unavailable while acquiring the reschedule lock.");

                throw new ConflictException(
                    "Another booking or reschedule for this doctor is in progress. Please retry.");
            }

            var newStartUtc = cmd.NewScheduledAtUtc.Kind switch
            {
                DateTimeKind.Utc => cmd.NewScheduledAtUtc,
                DateTimeKind.Local => cmd.NewScheduledAtUtc.ToUniversalTime(),
                _ => DateTime.SpecifyKind(
                    cmd.NewScheduledAtUtc,
                    DateTimeKind.Utc)
            };

            var strategy = _db.Database.CreateExecutionStrategy();

            // EF Core 10: use the explicit state/operation overload.
            var completed = await strategy.ExecuteAsync(
                state: 0,
                operation: async (_, _, executionToken) =>
                {
                    await using var transaction =
                        await _db.Database.BeginTransactionAsync(
                            IsolationLevel.Serializable,
                            executionToken);

                    try
                    {
                        // Refresh the appointment inside the transaction.
                        await _db.Entry(existing).ReloadAsync(executionToken);

                        var appt = existing;

                        var newEndUtc = newStartUtc.AddMinutes(
                            appt.DurationMinutes);

                        // Check the complete appointment interval.
                        if (await _repo.HasOverlappingAppointmentAsync(
                                appt.DoctorId,
                                newStartUtc,
                                newEndUtc,
                                appt.Id,
                                executionToken))
                        {
                            throw new ConflictException(
                                "The requested new time overlaps another appointment.");
                        }

                        appt.Reschedule(
                            newStartUtc,
                            cmd.ActorId,
                            _clock);

                        _repo.Update(appt);

                        await _uow.SaveChangesAsync(executionToken);

                        await transaction.CommitAsync(executionToken);

                        return true;
                    }
                    catch
                    {
                        await transaction.RollbackAsync(
                            CancellationToken.None);

                        _db.ChangeTracker.Clear();

                        throw;
                    }
                },
                verifySucceeded: null,
                cancellationToken: ct);

            if (!completed)
                throw new InvalidOperationException(
                    "Appointment rescheduling did not complete.");
        }
        catch (RedisLockUnavailableException)
        {
            throw;
        }
        catch (RedisException ex)
        {
            _log.LogError(
                ex,
                "Redis failure while rescheduling appointment {AppointmentId}",
                cmd.AppointmentId);

            throw new RedisLockUnavailableException(
                "Rescheduling is temporarily unavailable because Redis could not coordinate the change.",
                ex);
        }
    }

}
