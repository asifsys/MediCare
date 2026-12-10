namespace Doctor.Api.Features.Shared;

/// <summary>
/// One page of results plus the total count, so the UI can build pagination without a second request.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int Size);

/// <summary>
/// Slim doctor row for directory lists. Heavy fields like the bio are left out.
/// </summary>
public sealed class DoctorListItemDto
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string FirstName { get; init; } = default!;
    public string LastName { get; init; } = default!;
    public string LicenseNumber { get; init; } = default!;
    public decimal ConsultationFee { get; init; }
    public int YearsExperience { get; init; }
    public bool IsVerified { get; init; }
    public double Rating { get; init; }
}

/// <summary>
/// Full doctor profile including specialties and availability. DTOs separate what the API returns from the
/// domain model, so internal changes do not break clients.
/// </summary>
public sealed class DoctorDetailDto
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string FirstName { get; init; } = default!;
    public string LastName { get; init; } = default!;
    public string LicenseNumber { get; init; } = default!;
    public string? Bio { get; init; }
    public decimal ConsultationFee { get; init; }
    public int YearsExperience { get; init; }
    public bool IsVerified { get; init; }
    public double Rating { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }

    public List<SpecialtyDto> Specialties { get; set; } = [];
    public List<AvailabilitySlotDto> Availability { get; set; } = [];
}

/// <summary>
/// Specialty as shown to clients.
/// </summary>
public sealed record SpecialtyDto(Guid Id, string Name, string Code);

/// <summary>
/// Availability window as shown to clients.
/// </summary>

//public sealed record AvailabilitySlotDto(
//    Guid Id, DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime,
//    int SlotMinutes, bool IsActive);

public sealed class AvailabilitySlotDto
{
    public int Id { get; set; }

    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public int SlotMinutes { get; set; }

    public bool IsActive { get; set; }
}