using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Notification.Api.Infrastructure.Repositories;

namespace Notification.Api.Features.MarkRead;

/// <summary>
/// Marks one notification as read, after checking it belongs to the caller.
/// </summary>
public sealed class MarkReadHandler : IRequestHandler<MarkReadCommand>
{
    private readonly INotificationRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public MarkReadHandler(INotificationRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task Handle(MarkReadCommand cmd, CancellationToken ct)
    {
        var n = await _repo.GetByIdAsync(cmd.NotificationId, ct)
            ?? throw new NotFoundException("Notification", cmd.NotificationId);

        // Users may only touch their own notifications; this stops someone from marking another person's
        // messages by guessing ids.
        if (n.UserId != cmd.UserId)
            throw new ForbiddenException("You cannot mark someone else's notification as read.");

        n.MarkRead(_clock);
        await _uow.SaveChangesAsync(ct);
    }
}

/// <summary>
/// Marks all of a user's unread notifications as read with a single bulk update.
/// </summary>
public sealed class MarkAllReadHandler : IRequestHandler<MarkAllReadCommand, int>
{
    private readonly INotificationRepository _repo;
    public MarkAllReadHandler(INotificationRepository repo)
    {
        _repo = repo;
    }

    public Task<int> Handle(MarkAllReadCommand cmd, CancellationToken ct)
    {
        return _repo.MarkAllReadAsync(cmd.UserId, ct);
    }
}