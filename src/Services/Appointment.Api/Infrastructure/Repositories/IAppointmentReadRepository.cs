using Appointment.Api.Features.Shared;

namespace Appointment.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for read-only appointment queries (search and detail), kept apart from the write repository.
/// </summary>
public interface IAppointmentReadRepository
{
    Task<PagedResult<AppointmentListItemDto>> SearchAsync(
        Guid? filterPatientId, Guid? filterDoctorId,
        string? status, string? type,
        DateTime? fromUtc, DateTime? toUtc,
        string? query, Dictionary<string, string>? columnFilters,
        string? sortBy, string sortDir, int page, int size,
        CancellationToken ct = default);

    Task<AppointmentDetailDto?> GetDetailAsync(Guid id, CancellationToken ct = default);
}