
using MediCare.Common.Exceptions;
using MediCare.SharedKernel;

namespace Doctor.Api.Domain;

/// <summary>
/// A period when a doctor is unavailable (holiday, conference). It is stored in the database but no endpoint
/// or use case creates or reads it yet.
/// </summary>
public class TimeOff : Entity
{
    public Guid DoctorId { get; private set; }
    public DateTime StartUtc { get; private set; }
    public DateTime EndUtc { get; private set; }
    public string Reason { get; private set; } = default!;

    private TimeOff() { }

    public static TimeOff Create(Guid doctorId, DateTime startUtc, DateTime endUtc, string reason)
    {
        if (endUtc <= startUtc)
            throw new DomainException("End must be after start.");
        return new TimeOff
        {
            DoctorId = doctorId,
            StartUtc = startUtc,
            EndUtc = endUtc,
            Reason = reason
        };
    }
}