using MediatR;

namespace Patient.Api.Features.AddMedicalHistory;

/// <summary>
/// Request to record a medical condition for a patient.
/// </summary>
public sealed record AddMedicalHistoryCommand(
    Guid PatientId,
    string Condition,
    DateOnly? DiagnosedOn,
    string? Notes) : IRequest<Guid>;