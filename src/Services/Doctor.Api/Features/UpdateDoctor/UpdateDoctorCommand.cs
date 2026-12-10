using MediatR;

namespace Doctor.Api.Features.UpdateDoctor;

/// <summary>
/// Partial update of an existing doctor profile. Only non-null fields are changed.
/// </summary>
public sealed record UpdateDoctorCommand(
    Guid Id,
    string? Bio,
    decimal? ConsultationFee,
    bool? Verify,
    string? FirstName = null,
    string? LastName = null,
    string? LicenseNumber = null,
    int? YearsExperience = null) : IRequest;
