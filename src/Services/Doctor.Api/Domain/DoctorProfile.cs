using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using MediCare.SharedKernel;

namespace Doctor.Api.Domain;

/// <summary>
/// Aggregate root for a doctor: identity, licence, fee, specialties and availability. Everything is changed
/// through its methods so rules such as 'no overlapping availability' and 'fee cannot be negative' always
/// apply.
/// </summary>
public class DoctorProfile : AggregateRoot
{
    public Guid UserId { get; private set; }
    public string FirstName { get; private set; } = default!;
    public string LastName { get; private set; } = default!;
    public string LicenseNumber { get; private set; } = default!;
    public string? Bio { get; private set; }
    public decimal ConsultationFee { get; private set; }
    public int YearsExperience { get; private set; }
    public bool IsVerified { get; private set; }
    public double Rating { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private readonly List<DoctorSpecialty> _specialties = [];
    public IReadOnlyList<DoctorSpecialty> Specialties
    {
        get
        {
            return [.. _specialties];
        }
    }

    private readonly List<AvailabilitySlot> _availability = [];
    public IReadOnlyList<AvailabilitySlot> Availability
    {
        get
        {
            return [.. _availability];
        }
    }

    private DoctorProfile() { }

    /// <summary>
    /// The only way to create a doctor. Names, licence, fee and experience are validated; the profile starts
    /// unverified until an admin checks the credentials.
    /// </summary>
    public static DoctorProfile Create(
        Guid userId,
        string firstName,
        string lastName,
        string licenseNumber,
        decimal consultationFee,
        int yearsExperience,
        IClock clock)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new DomainException("First name is required.");
        if (string.IsNullOrWhiteSpace(lastName))
            throw new DomainException("Last name is required.");
        if (string.IsNullOrWhiteSpace(licenseNumber))
            throw new DomainException("License number is required.");
        if (consultationFee < 0)
            throw new DomainException("Consultation fee cannot be negative.");
        if (yearsExperience < 0)
            throw new DomainException("Years of experience cannot be negative.");

        return new DoctorProfile
        {
            UserId = userId,
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            LicenseNumber = licenseNumber.Trim(),
            ConsultationFee = consultationFee,
            YearsExperience = yearsExperience,
            // New doctors start unverified; an admin must confirm the licence before patients can trust the
            // profile.
            IsVerified = false,
            Rating = 0,
            CreatedAt = clock.UtcNow,
            UpdatedAt = clock.UtcNow
        };
    }

    public void UpdateBio(string? bio, IClock clock)
    {
        Bio = bio?.Trim();
        UpdatedAt = clock.UtcNow;
    }

    public void UpdateProfessionalDetails(
        string firstName,
        string lastName,
        string licenseNumber,
        int yearsExperience,
        IClock clock)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new DomainException("First name is required.");
        if (string.IsNullOrWhiteSpace(lastName))
            throw new DomainException("Last name is required.");
        if (string.IsNullOrWhiteSpace(licenseNumber))
            throw new DomainException("License number is required.");
        if (yearsExperience < 0 || yearsExperience > 80)
            throw new DomainException("Years of experience must be between 0 and 80.");

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        LicenseNumber = licenseNumber.Trim();
        YearsExperience = yearsExperience;
        UpdatedAt = clock.UtcNow;
    }

    public void UpdateFee(decimal fee, IClock clock)
    {
        if (fee < 0) throw new DomainException("Fee cannot be negative.");
        ConsultationFee = fee;
        UpdatedAt = clock.UtcNow;
    }

    /// <summary>
    /// Marks the licence and credentials as checked. Patients can rely on verified doctors.
    /// </summary>
    public void Verify(IClock clock)
    {
        IsVerified = true;
        UpdatedAt = clock.UtcNow;
    }

    /// <summary>
    /// Adds a specialty once; repeating the same one is silently ignored.
    /// </summary>
    public void AddSpecialty(Guid specialtyId, IClock clock)
    {
        if (_specialties.Any(s => s.SpecialtyId == specialtyId)) return;
        _specialties.Add(DoctorSpecialty.Create(Id, specialtyId));
        UpdatedAt = clock.UtcNow;
    }

    public void RemoveSpecialty(Guid specialtyId, IClock clock)
    {
        var existing = _specialties.FirstOrDefault(s => s.SpecialtyId == specialtyId);
        if (existing is null) return;
        _specialties.Remove(existing);
        UpdatedAt = clock.UtcNow;
    }

    /// <summary>
    /// Adds a weekly window if it does not overlap an active one on the same weekday, so a doctor can never
    /// be double-scheduled.
    /// </summary>
    public Guid AddAvailability(
        DayOfWeek day,
        TimeOnly start,
        TimeOnly end,
        int slotMinutes,
        IClock clock)
    {
        // overlap check
        // Two ranges overlap when each starts before the other ends.
        bool overlaps = _availability.Any(a =>
            a.DayOfWeek == day &&
            a.IsActive &&
            start < a.EndTime && end > a.StartTime);

        if (overlaps)
            throw new DomainException("This time range overlaps an existing availability slot.");

        var slot = AvailabilitySlot.Create(Id, day, start, end, slotMinutes);
        _availability.Add(slot);
        UpdatedAt = clock.UtcNow;
        return slot.Id;
    }

    /// <summary>
    /// Switches a window off instead of deleting it, so past data stays intact.
    /// </summary>
    public void DeactivateAvailability(Guid slotId, IClock clock)
    {
        var slot = _availability.FirstOrDefault(a => a.Id == slotId)
            ?? throw new NotFoundException("Availability slot", slotId);
        slot.Deactivate();
        UpdatedAt = clock.UtcNow;
    }
}