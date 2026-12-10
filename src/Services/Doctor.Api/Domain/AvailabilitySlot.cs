using MediCare.Common.Exceptions;
using MediCare.SharedKernel;

namespace Doctor.Api.Domain;

/// <summary>
/// A recurring weekly window in which a doctor can see patients (for example Mondays 09:00-12:00 in 30-minute
/// slots). It is part of the doctor aggregate and is created only through the doctor, so overlaps can be
/// checked.
/// </summary>
public class AvailabilitySlot : Entity
{
    public Guid DoctorId { get; private set; }
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public int SlotMinutes { get; private set; }
    public bool IsActive { get; private set; } = true;

    private AvailabilitySlot() { }

    /// <summary>
    /// Validates a new window: it must end after it starts, slots must be 5-120 minutes and a slot must fit
    /// inside the window.
    /// </summary>
    internal static AvailabilitySlot Create(Guid doctorId, DayOfWeek day, TimeOnly start, TimeOnly end, int slotMinutes)
    {
        if (end <= start)
            throw new DomainException("End time must be after start time.");
        if (slotMinutes < 5 || slotMinutes > 120)
            throw new DomainException("Slot duration must be between 5 and 120 minutes.");
        // A single slot cannot be longer than the whole window.
        if (slotMinutes > (end - start).TotalMinutes)
            throw new DomainException("Slot duration exceeds the availability window.");

        return new AvailabilitySlot
        {
            DoctorId = doctorId,
            DayOfWeek = day,
            StartTime = start,
            EndTime = end,
            SlotMinutes = slotMinutes,
            IsActive = true
        };
    }

    /// <summary>
    /// Changes an existing window. NOTE: its rules are weaker than Create (no maximum slot length or window-
    /// fit check).
    /// </summary>
    public void Update(TimeOnly start, TimeOnly end, int slotMinutes)
    {
        if (end <= start) throw new DomainException("End time must be after start time.");
        if (slotMinutes < 5) throw new DomainException("Slot duration must be at least 5 minutes.");
        StartTime = start;
        EndTime = end;
        SlotMinutes = slotMinutes;
    }

    public void Deactivate()
    {
        IsActive = false;
    }
    public void Activate()
    {
        IsActive = true;
    }
}