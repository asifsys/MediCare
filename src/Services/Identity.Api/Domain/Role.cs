using MediCare.SharedKernel;

namespace Identity.Api.Domain;

/// <summary>
/// Authorization group (Patient, Doctor or Admin) assigned to every user. The private constructor plus Create
/// factory stops half-built roles from being created elsewhere.
/// </summary>
public class  Role : Entity 
{
    public string Name { get; set; } = default!;   // ← this is what's missing
    public string? Description { get; set; }

    private Role() { }

    public static Role Create(string name, string? description = null)
    {
        return new() { Name = name, Description = description };
    }
}