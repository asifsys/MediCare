using Appointment.Api.Domain;
using MediatR;

namespace Appointment.Api.Features.BookAppointment;

/// <summary>
/// Request to book a visit. The doctor's name and fee are copied onto the appointment (a snapshot) so past
/// appointments keep showing what was true at booking time.
/// </summary>
public sealed record BookAppointmentCommand(
    Guid PatientId,
    string PatientFullName,
    Guid DoctorId,
    string DoctorNameSnapshot,
    DateTime ScheduledAtUtc,
    int DurationMinutes,
    AppointmentType Type,
    string? Reason,
    decimal ConsultationFee) : IRequest<Guid>;