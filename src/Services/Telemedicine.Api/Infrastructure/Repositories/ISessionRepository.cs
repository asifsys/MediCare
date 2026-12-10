using Telemedicine.Api.Domain;

namespace Telemedicine.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for loading and saving session aggregates.
/// </summary>
public interface ISessionRepository
{
    Task<TelemedSession?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<TelemedSession?> GetByAppointmentAsync(Guid appointmentId, CancellationToken ct = default);
    Task AddAsync(TelemedSession session, CancellationToken ct = default);
    void Update(TelemedSession session);
}