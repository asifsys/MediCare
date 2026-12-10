using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Notification.Api.Hubs;

/// <summary>
/// SignalR hub that pushes notifications to the browser in real time, so users see them without refreshing.
/// Only signed-in users can connect.
/// </summary>
[Authorize]
public class NotificationsHub : Hub
{
    /// <summary>
    /// When a browser connects, put it in a group named after the user. Sending to that group later reaches
    /// all of the user's open tabs and nobody else.
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue("sub");
        if (!string.IsNullOrEmpty(userId))
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{userId}");

        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Remove the connection from the user's group when the browser disconnects.
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? ex)
    {
        var userId = Context.User?.FindFirstValue("sub");
        if (!string.IsNullOrEmpty(userId))
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user:{userId}");

        await base.OnDisconnectedAsync(ex);
    }
}