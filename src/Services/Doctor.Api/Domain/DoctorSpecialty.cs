using MediCare.SharedKernel;

namespace Doctor.Api.Domain;

/// <summary>
/// Link between a doctor and a specialty (many-to-many). Created only through the doctor.
/// </summary>
public class DoctorSpecialty : Entity
{
    public Guid DoctorId { get; private set; }
    public Guid SpecialtyId { get; private set; }
    public Specialty Specialty { get; private set; } = default!;

    private DoctorSpecialty() { }

    internal static DoctorSpecialty Create(Guid doctorId, Guid specialtyId)
    {
        return new() { DoctorId = doctorId, SpecialtyId = specialtyId };
    }
}