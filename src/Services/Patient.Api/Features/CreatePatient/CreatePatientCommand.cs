using MediatR;

namespace Patient.Api.Features.CreatePatient;

/// <summary>
/// Request to create the medical profile that belongs to a user account.
/// </summary>
public sealed record CreatePatientCommand(
    Guid UserId,
    string FirstName,
    string LastName,
    DateOnly Dob,
    string Gender,
    string? Phone,
    string? BloodGroup) : IRequest<Guid>;