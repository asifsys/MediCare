namespace Patient.Api.Features.Shared;

/// <summary>
/// One page of results plus the total count, so the UI can build pagination without a second request.
/// </summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Total,
    int Page,
    int Size);

/// <summary>
/// Slim patient row for lists. Detailed and sensitive fields such as address and insurance are left out.
/// </summary>
public sealed class PatientListItemDto
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string FirstName { get; init; } = default!;
    public string LastName { get; init; } = default!;
    public DateOnly Dob { get; init; }
    public string Gender { get; init; } = default!;
    public string? BloodGroup { get; init; }
    public string? Phone { get; init; }
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Full patient record including medical history and allergies. DTOs separate what the API returns from the
/// domain model, so internal changes do not break clients.
/// </summary>
public sealed class PatientDetailDto
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string FirstName { get; init; } = default!;
    public string LastName { get; init; } = default!;
    public DateOnly Dob { get; init; }
    public string Gender { get; init; } = default!;
    public string? BloodGroup { get; init; }
    public string? Phone { get; init; }
    public string? Address { get; init; }
    public string? EmergencyContactName { get; init; }
    public string? EmergencyContactPhone { get; init; }
    public string? InsuranceProvider { get; init; }
    public string? InsuranceNumber { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }

    public List<MedicalHistoryDto> MedicalHistory { get; set; } = [];
    public List<AllergyDto> Allergies { get; set; } = [];
}

/// <summary>
/// A history entry as shown to clients.
/// </summary>
public sealed record MedicalHistoryDto(
    string Condition,
    DateTime? DiagnosedOn,
    string? Notes);

/// <summary>
/// An allergy as shown to clients.
/// </summary>
public sealed record AllergyDto(
    string Allergen,
    string Severity,
    string? Reaction);