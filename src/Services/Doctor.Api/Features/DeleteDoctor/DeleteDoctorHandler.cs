using Doctor.Api.Infrastructure.Repositories;
using MediCare.Common.Exceptions;
using MediatR;

namespace Doctor.Api.Features.DeleteDoctor;

public sealed class DeleteDoctorHandler : IRequestHandler<DeleteDoctorCommand>
{
    private readonly IDoctorRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteDoctorHandler(IDoctorRepository repository, IUnitOfWork unitOfWork)
        => (_repository, _unitOfWork) = (repository, unitOfWork);

    public async Task Handle(DeleteDoctorCommand request, CancellationToken cancellationToken)
    {
        var doctor = await _repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("Doctor", request.Id);

        // EF mappings cascade to specialties and availability windows. The identity account is
        // intentionally retained; this endpoint deletes only the doctor profile.
        _repository.Remove(doctor);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
