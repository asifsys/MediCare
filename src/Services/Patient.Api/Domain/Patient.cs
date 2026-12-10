using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using MediCare.SharedKernel;

namespace Patient.Api.Domain;

/// <summary>
/// Aggregate root for a patient: personal details, emergency contact, insurance, medical history and
/// allergies. Everything changes through its methods, so trimming and validation rules always apply and
/// history can only be added through the patient.
/// </summary>
public class PatientProfile : Entity, IAggregateRoot
{
    public Guid UserId { get; private set; }
    public string FirstName { get; private set; } = default!;
    public string LastName { get; private set; } = default!;
    public DateOnly Dob { get; private set; }
    public string Gender { get; private set; } = default!;
    public string? BloodGroup { get; private set; }
    public string? Phone { get; private set; }
    public string? Address { get; private set; }
    public string? EmergencyContactName { get; private set; }
    public string? EmergencyContactPhone { get; private set; }
    public string? InsuranceProvider { get; private set; }
    public string? InsuranceNumber { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private readonly List<MedicalHistory> _medicalHistory = [];
    public IReadOnlyList<MedicalHistory> MedicalHistory
    {
        get
        {
            return [.. _medicalHistory];
        }
    }

    private readonly List<Allergy> _allergies = [];
    public IReadOnlyList<Allergy> Allergies
    {
        get
        {
            return [.. _allergies];
        }
    }

    private PatientProfile() { }   // EF Core

    /// <summary>
    /// The only way to create a patient. Names are required and the birth date must be in the past.
    /// </summary>
    public static PatientProfile Create(
        Guid userId,
        string firstName,
        string lastName,
        DateOnly dob,
        string gender,
        IClock clock)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new DomainException("First name is required.");
        if (string.IsNullOrWhiteSpace(lastName))
            throw new DomainException("Last name is required.");
        // A date of birth must be before today.
        if (dob >= DateOnly.FromDateTime(clock.UtcNow))
            throw new DomainException("Date of birth must be in the past.");

        return new PatientProfile
        {
            UserId = userId,
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            Dob = dob,
            Gender = gender,
            CreatedAt = clock.UtcNow,
            UpdatedAt = clock.UtcNow
        };
    }

    /// <summary>
    /// Replaces the contact details. Passing null clears a value.
    /// </summary>
    public void UpdateContact(
        string? phone,
        string? address,
        string? emergencyContactName,
        string? emergencyContactPhone,
        IClock clock)
    {
        Phone = phone?.Trim();
        Address = address?.Trim();
        EmergencyContactName = emergencyContactName?.Trim();
        EmergencyContactPhone = emergencyContactPhone?.Trim();
        UpdatedAt = clock.UtcNow;
    }

    /// <summary>
    /// Replaces the insurance details. Passing null clears a value.
    /// </summary>
    public void UpdateInsurance(string? provider, string? number, IClock clock)
    {
        InsuranceProvider = provider?.Trim();
        InsuranceNumber = number?.Trim();
        UpdatedAt = clock.UtcNow;
    }

    /// <summary>
    /// Sets the blood group, which matters in emergencies.
    /// </summary>
    public void SetBloodGroup(string bloodGroup, IClock clock)
    {
        BloodGroup = bloodGroup;
        UpdatedAt = clock.UtcNow;
    }

    /// <summary>
    /// Adds a history entry. History is only added through the patient so it always belongs to a real
    /// profile.
    /// </summary>
    public void AddMedicalHistory(MedicalHistory entry)
    {
        _medicalHistory.Add(entry);
    }
    /// <summary>
    /// Adds an allergy through the aggregate so it always belongs to a real profile.
    /// </summary>
    public void AddAllergy(Allergy allergy)
    {
        _allergies.Add(allergy);
    }
}