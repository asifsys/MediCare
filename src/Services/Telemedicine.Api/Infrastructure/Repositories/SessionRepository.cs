using Microsoft.EntityFrameworkCore;
using Telemedicine.Api.Domain;

namespace Telemedicine.Api.Infrastructure.Repositories;

/// <summary>
/// Write side: loads and stores session aggregates through EF Core.
/// </summary>
public sealed class SessionRepository : ISessionRepository
{
    private readonly TelemedDbContext _db;
    public SessionRepository(TelemedDbContext db)
    {
        _db = db;
    }

    public Task<TelemedSession?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return _db.Sessions.FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public Task<TelemedSession?> GetByAppointmentAsync(
        Guid appointmentId, CancellationToken ct = default)
    {
        return _db.Sessions.FirstOrDefaultAsync(s => s.AppointmentId == appointmentId, ct);
    }

    public async Task AddAsync(TelemedSession session, CancellationToken ct = default)
    {
        await _db.Sessions.AddAsync(session, ct);
    }

    public void Update(TelemedSession session)
    {
        _db.Sessions.Update(session);
    }
}