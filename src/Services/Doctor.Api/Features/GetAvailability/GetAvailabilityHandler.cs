using MediatR;
using MediCare.Common.Exceptions;
using Doctor.Api.Features.Shared;
using Doctor.Api.Infrastructure.Repositories;

namespace Doctor.Api.Features.GetAvailability;

/// <summary>
/// Read-only: returns a doctor's active availability windows, or not-found when the doctor does not exist.
/// </summary>
public sealed class GetAvailabilityHandler
    : IRequestHandler<GetAvailabilityQuery, IReadOnlyList<AvailabilitySlotDto>>
{
    private readonly IDoctorReadRepository _read;
    public GetAvailabilityHandler(IDoctorReadRepository read)
    {
        _read = read;
    }

    public async Task<IReadOnlyList<AvailabilitySlotDto>> Handle(
        GetAvailabilityQuery q, CancellationToken ct)
    {
        var doc = await _read.GetDetailAsync(q.DoctorId, ct)
            ?? throw new NotFoundException("Doctor", q.DoctorId);
        return doc.Availability;
    }
}