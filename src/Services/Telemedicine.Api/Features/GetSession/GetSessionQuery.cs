using MediatR;
using Telemedicine.Api.Features.Shared;

namespace Telemedicine.Api.Features.GetSession;

/// <summary>
/// Query for a single session.
/// </summary>
public sealed record GetSessionQuery(Guid SessionId) : IRequest<SessionDto>;