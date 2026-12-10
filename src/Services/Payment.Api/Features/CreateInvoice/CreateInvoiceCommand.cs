using MediatR;

namespace Payment.Api.Features.CreateInvoice;

/// <summary>
/// Request to raise an invoice for a booked appointment.
/// </summary>
public sealed record CreateInvoiceCommand( Guid AppointmentId, Guid PatientId, decimal Amount) : IRequest<Guid>;