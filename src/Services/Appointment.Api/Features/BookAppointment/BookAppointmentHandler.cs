using MediatR;
using Appointment.Api.Features.Shared;

namespace Appointment.Api.Features.BookAppointment;

/// <summary>
/// Use case handler for booking. It delegates to the booking service because booking needs a distributed lock
/// to avoid double bookings.
/// </summary>
public sealed class BookAppointmentHandler : IRequestHandler<BookAppointmentCommand, Guid>
{
    private readonly IAppointmentBookingService _booking;
    public BookAppointmentHandler(IAppointmentBookingService booking)
    {
        _booking = booking;
    }

    public Task<Guid> Handle(BookAppointmentCommand cmd, CancellationToken ct)
    {
        return _booking.BookAsync(cmd, ct);
    }
}
