using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notification.Api.Features.GetMyNotifications;
using Notification.Api.Features.MarkRead;
using Notification.Api.Features.Shared.CreateNotification;
using System.Security.Cryptography;
using System.Text;

namespace Notification.Api.Controllers;

/// <summary>
/// HTTP surface for a user's inbox. Every call is scoped to the signed-in user, so nobody can list or change
/// another person's notifications.
/// </summary>
[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly IMediator _mediator;
    public NotificationsController(IMediator m)
    {
        _mediator = m;
    }

    /// <summary>
    /// The caller's user id from the token's 'sub' claim; a token without it is rejected.
    /// </summary>
    private Guid CurrentUserId
    {
        get
        {
            return Guid.Parse(User.FindFirstValue("sub")
                ?? throw new UnauthorizedAccessException("Missing sub claim."));
        }
    }

    /// <summary>
    /// The caller's notifications, newest first, optionally only unread.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        return Ok(await _mediator.Send(
            new GetMyNotificationsQuery(CurrentUserId, unreadOnly, page, size), ct));
    }

    /// <summary>
    /// Marks one of the caller's notifications as read.
    /// </summary>
    /// <summary>
    /// Creates a notification for a user. Called by the other MediCare services (Appointment, Examination), NOT by
    /// browsers: it needs the shared secret in the X-Internal-Key header ("Internal:ApiKey" in appsettings).
    ///
    /// WHY: the original design relied on RabbitMQ events (AppointmentBooked, PaymentSucceeded ...) to create
    /// notifications, but no service ever published those events, so the Notifications page was always empty.
    /// This direct call needs no message broker.
    /// </summary>
    [HttpPost("internal")]
    [AllowAnonymous]
    public async Task<IActionResult> CreateInternal(
        [FromBody] CreateNotificationCommand cmd,
        [FromHeader(Name = "X-Internal-Key")] string? key,
        [FromServices] IConfiguration config,
        CancellationToken ct)
    {
        var expected = config["Internal:ApiKey"];
        if (string.IsNullOrWhiteSpace(expected) || string.IsNullOrEmpty(key)
            || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(expected)))
            return Unauthorized(new { error = new { message = "Invalid internal key." } });

        var id = await _mediator.Send(cmd, ct);
        return Ok(new { id });
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new MarkReadCommand(id, CurrentUserId), ct);
        return NoContent();
    }

    /// <summary>
    /// Marks all of the caller's notifications as read and returns how many changed.
    /// </summary>
    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        var count = await _mediator.Send(new MarkAllReadCommand(CurrentUserId), ct);
        return Ok(new { count });
    }
}