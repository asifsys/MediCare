using MediCare.Common.Exceptions;
using MediCare.SharedKernel;

namespace Doctor.Api.Domain;

/// <summary>
/// Medical specialty (for example Cardiology) used to filter the doctor search. A short unique code is kept
/// next to the display name.
/// </summary>
public class Specialty : Entity
{
    public string Name { get; private set; } = default!;
    public string Code { get; private set; } = default!;

    private Specialty() { }

    public static Specialty Create(string name, string code)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Specialty name is required.");
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Specialty code is required.");

        return new Specialty { Name = name.Trim(), Code = code.Trim().ToUpperInvariant() };
    }
}