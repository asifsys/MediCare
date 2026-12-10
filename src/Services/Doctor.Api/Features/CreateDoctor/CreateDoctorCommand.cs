using MediatR;

namespace Doctor.Api.Features.CreateDoctor;

/// <summary>
/// Request to create the professional profile for an existing user account.
/// </summary>
public sealed record CreateDoctorCommand(
    Guid UserId,
    string FirstName,
    string LastName,
    string LicenseNumber,
    decimal ConsultationFee,
    int YearsExperience) : IRequest<Guid>;