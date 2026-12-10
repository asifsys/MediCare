using MediatR;

namespace Patient.Api.Features.UpdatePatient;

/// <summary>
/// Request to change a patient's contact and insurance details.
/// </summary>
public sealed record UpdatePatientCommand(
    Guid Id,
    string? Phone,
    string? Address,
    string? EmergencyContactName,
    string? EmergencyContactPhone,
    string? InsuranceProvider,
    string? InsuranceNumber) : IRequest;