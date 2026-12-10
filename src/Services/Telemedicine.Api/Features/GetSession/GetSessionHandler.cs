using MediatR;
using MediCare.Common.Exceptions;
using Telemedicine.Api.Features.Shared;
using Telemedicine.Api.Infrastructure.Repositories;

namespace Telemedicine.Api.Features.GetSession;

/// <summary>
/// Read-only: returns a session or not-found. It does not check who is asking.
/// </summary>
public sealed class GetSessionHandler : IRequestHandler<GetSessionQuery, SessionDto>
{
    private readonly ISessionReadRepository _read;
    public GetSessionHandler(ISessionReadRepository read)
    {
        _read = read;
    }

    public async Task<SessionDto> Handle(GetSessionQuery q, CancellationToken ct)
    {
        return await _read.GetDetailAsync(q.SessionId, ct)
            ?? throw new NotFoundException("Session", q.SessionId);
    }
}