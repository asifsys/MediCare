using MediatR;

namespace Doctor.Api.Features.DeleteDoctor;

public sealed record DeleteDoctorCommand(Guid Id) : IRequest;
