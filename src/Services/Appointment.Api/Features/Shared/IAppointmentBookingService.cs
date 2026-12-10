using System.Data;
using Appointment.Api.Domain;
using Appointment.Api.Infrastructure;
using Appointment.Api.Infrastructure.Repositories;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Microsoft.EntityFrameworkCore;
using RedLockNet;
using StackExchange.Redis;

namespace Appointment.Api.Features.Shared;

/// <summary>
/// Contract for the booking workflow, so the handler does not depend on the locking and persistence details.
/// </summary>
/// 
public interface IAppointmentBookingService
{
    Task<Guid> BookAsync(BookAppointment.BookAppointmentCommand cmd, CancellationToken ct);
}

/// <summary>Signals that booking coordination is unavailable, not that the requested slot is occupied.</summary>
public sealed class RedisLockUnavailableException : Exception
{
    public RedisLockUnavailableException(string message, Exception? inner = null)
        : base(message, inner) { }
}

/// <summary>
/// Coordinates booking attempts across Appointment.Api instances using Redis/RedLock.
/// SQL remains the source of truth: availability is re-checked after acquiring the lock and
/// the appointment is persisted using EF Core's atomic SaveChanges transaction.
/// </summary>
public sealed class AppointmentBookingService : IAppointmentBookingService
{
    private static readonly TimeSpan LockExpiry = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan LockRetry = TimeSpan.FromMilliseconds(200);

    private readonly IDistributedLockFactory _lockFactory;
    private readonly IConnectionMultiplexer _redis;
    private readonly IAppointmentRepository _repo;
    private readonly AppointmentDbContext _db;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ILogger<AppointmentBookingService> _log;

    public AppointmentBookingService(
        IDistributedLockFactory lockFactory,
        IConnectionMultiplexer redis,
        IAppointmentRepository repo,
        AppointmentDbContext db,
        IUnitOfWork uow,
        IClock clock,
        ILogger<AppointmentBookingService> log)
    {
        (_lockFactory, _redis, _repo, _db, _uow, _clock, _log) =
            (lockFactory, redis, repo, db, uow, clock, log);
    }

    public async Task<Guid> BookAsync(BookAppointment.BookAppointmentCommand cmd, CancellationToken ct)
    {
        if (!_redis.IsConnected)
            throw new RedisLockUnavailableException(
                "Appointment booking is temporarily unavailable because the booking coordination service is offline.");

        // The current domain supports variable appointment durations. Locking only the exact start minute
        // would allow 10:00-10:30 and 10:15-10:45 to use different locks. A doctor-level lock prevents that.
        var resource = $"medicare:appointment:doctor:{cmd.DoctorId:N}";

        try
        {
            await using var handle = await _lockFactory.CreateLockAsync(
                resource,
                expiryTime: LockExpiry,
                waitTime: LockWait,
                retryTime: LockRetry);

            if (!handle.IsAcquired)
            {
                if (!_redis.IsConnected)
                    throw new RedisLockUnavailableException(
                        "Redis became unavailable while acquiring the appointment lock.");

                throw new ConflictException(
                    "Another booking for this doctor is being processed. Please retry shortly.");
            }

            ct.ThrowIfCancellationRequested();

            var requestedStartUtc = NormalizeUtc(cmd.ScheduledAtUtc);
            var requestedEndUtc = requestedStartUtc.AddMinutes(cmd.DurationMinutes);

            // Redis reduces cross-instance contention. SQL SERIALIZABLE is the final correctness boundary:
            // even if a Redis lease is lost during a failover, SQL range locks protect the overlap check
            // and insert against another transaction using this same database.
            var strategy = _db.Database.CreateExecutionStrategy();
            var appointmentId = await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, ct);
                try
                {
                    if (await _repo.HasOverlappingAppointmentAsync(
                            cmd.DoctorId, requestedStartUtc, requestedEndUtc, null, ct))
                    {
                        throw new ConflictException("This appointment time overlaps an existing appointment.");
                    }

                    var appt = AppointmentRecord.Book(
                        cmd.PatientId,
                        cmd.PatientFullName,
                        cmd.DoctorId,
                        cmd.DoctorNameSnapshot,
                        requestedStartUtc,
                        cmd.DurationMinutes,
                        cmd.Type,
                        cmd.Reason,
                        cmd.ConsultationFee,
                        _clock);

                    await _repo.AddAsync(appt, ct);
                    await _uow.SaveChangesAsync(ct);
                    await transaction.CommitAsync(ct);
                    return appt.Id;
                }
                catch
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    // A transient SQL retry must not reuse entities left Added/Modified by the failed attempt.
                    _db.ChangeTracker.Clear();
                    throw;
                }
            });

            _log.LogInformation(
                "Appointment {AppointmentId} booked for doctor {DoctorId}; Redis lock {Resource} held",
                appointmentId, cmd.DoctorId, resource);

            return appointmentId;
        }
        catch (RedisLockUnavailableException)
        {
            throw;
        }
        catch (RedisException ex)
        {
            _log.LogError(ex, "Redis failure while acquiring appointment lock for doctor {DoctorId}", cmd.DoctorId);
            throw new RedisLockUnavailableException(
                "Appointment booking is temporarily unavailable because Redis could not coordinate the booking.", ex);
        }
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
