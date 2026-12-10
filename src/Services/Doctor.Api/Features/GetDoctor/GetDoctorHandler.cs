using Doctor.Api.Features.GetDoctor;
using Doctor.Api.Features.Shared;
using Doctor.Api.Infrastructure.Repositories;
using MediatR;
using MediCare.Common.Exceptions;

/// <summary>
/// Read-only: returns one doctor's full profile or not-found.
/// </summary>
public sealed class GetDoctorHandler : IRequestHandler<GetDoctorQuery, DoctorDetailDto>
{
    private readonly IDoctorReadRepository _read;

    public GetDoctorHandler(IDoctorReadRepository read)
    {
        _read = read;
    }

    public async Task<DoctorDetailDto> Handle(GetDoctorQuery q, CancellationToken ct)
    {
        return await _read.GetDetailAsync(q.Id, ct)
            ?? throw new NotFoundException("Doctor", q.Id);
    }
}