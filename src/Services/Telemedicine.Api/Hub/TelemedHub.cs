using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Telemedicine.Api.Domain;
using Telemedicine.Api.Infrastructure;

namespace Telemedicine.Api.Hubs;

/// <summary>One connected participant of a consultation room.</summary>
public sealed record RoomMember(string Room, Guid UserId, string Role, string Name);

/// <summary>
/// Read-only view of who is currently connected to which room. The REST API uses it to tell a doctor that the
/// patient has arrived (the "patient is online" indicator that lets the doctor start the telehealth visit).
/// Per-instance memory: with several instances of this service a Redis backplane would be needed.
/// </summary>
public static class TelemedPresence
{
    internal static readonly ConcurrentDictionary<string, RoomMember> Connections = new();

    public static bool IsOnline(string room, string role)
    {
        return Connections.Values.Any(m => m.Room == room && m.Role == role);
    }
}

/// <summary>
/// SignalR hub for real-time call set-up (WebRTC signalling) and in-call chat. Only signed-in users can connect,
/// and a user can only join the room of an appointment in which they are the patient or the doctor
/// (previously anyone signed in could join any room by guessing its name).
/// </summary>
[Authorize]
public class TelemedHub : Hub
{
    private readonly TelemedDbContext _db;

    public TelemedHub(TelemedDbContext db)
    {
        _db = db;
    }

    private Guid CurrentUserId
    {
        get
        {
            return Guid.TryParse(Context.User?.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
        }
    }

    /// <summary>
    /// Puts the connection into a group named after the user so messages can be sent to that person directly.
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue("sub");
        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{userId}");
        }
        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Removes the connection from its room and tells the other people there that this peer left.
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? ex)
    {
        if (TelemedPresence.Connections.TryRemove(Context.ConnectionId, out var member))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, member.Room);
            await Clients.OthersInGroup(member.Room)
                .SendAsync("peer-left", new { connectionId = Context.ConnectionId, role = member.Role });
        }

        await base.OnDisconnectedAsync(ex);
    }

    /// <summary>
    /// Join a consultation room. The other participant is told that a peer joined so that one side can start
    /// the WebRTC offer. Rejected unless the caller is the patient or the doctor of that appointment.
    /// </summary>
    public async Task JoinRoom(string roomName)
    {
        var userId = CurrentUserId;
        var session = await _db.Sessions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.RoomName == roomName, Context.ConnectionAborted);

        if (session is null || userId == Guid.Empty || (session.PatientId != userId && session.DoctorId != userId))
            throw new HubException("You are not a participant of this consultation.");
        if (session.Status is SessionStatus.Ended or SessionStatus.Cancelled)
            throw new HubException("This consultation has already ended.");

        var role = session.DoctorId == userId ? "Doctor" : "Patient";
        var name = Context.User?.FindFirstValue("name") ?? role;
        TelemedPresence.Connections[Context.ConnectionId] = new RoomMember(roomName, userId, role, name);
        await Groups.AddToGroupAsync(Context.ConnectionId, roomName);

        await Clients.OthersInGroup(roomName)
            .SendAsync("peer-joined", new { connectionId = Context.ConnectionId, role, name });

        // Tell the newcomer who is already here. Without this, a participant who joins second never learns about the
        // first one and nobody starts the WebRTC offer (the "peer-joined" event only reaches people already inside).
        var peers = TelemedPresence.Connections
            .Where(kv => kv.Value.Room == roomName && kv.Key != Context.ConnectionId)
            .Select(kv => new { connectionId = kv.Key, role = kv.Value.Role, name = kv.Value.Name })
            .ToList();

        await Clients.Caller.SendAsync("joined", new { roomName, role, connectionId = Context.ConnectionId, peers });
    }

    /// <summary>
    /// Leave a consultation room.
    /// </summary>
    public async Task LeaveRoom(string roomName)
    {
        if (TelemedPresence.Connections.TryRemove(Context.ConnectionId, out var member))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomName);
            await Clients.OthersInGroup(roomName)
                .SendAsync("peer-left", new { connectionId = Context.ConnectionId, role = member.Role });
        }
    }

    /// <summary>
    /// Relay a WebRTC signalling message (offer, answer or ICE candidate) to one peer in the same room, or to
    /// everyone else in the room when the target is "*". A message can never be sent to a connection in
    /// another room.
    /// </summary>
    public async Task SendSignal(string targetConnectionId, string signal)
    {
        if (string.IsNullOrWhiteSpace(targetConnectionId)) return;
        if (!TelemedPresence.Connections.TryGetValue(Context.ConnectionId, out var me)) return;

        var payload = new { from = Context.ConnectionId, role = me.Role, signal };

        if (targetConnectionId == "*")
        {
            await Clients.OthersInGroup(me.Room).SendAsync("signal", payload);
        }
        else if (TelemedPresence.Connections.TryGetValue(targetConnectionId, out var target) && target.Room == me.Room)
        {
            await Clients.Client(targetConnectionId).SendAsync("signal", payload);
        }
    }

    /// <summary>
    /// Chat message during the consultation. Only people who joined the room can post to it.
    /// </summary>
    public async Task SendChatMessage(string roomName, string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        if (!TelemedPresence.Connections.TryGetValue(Context.ConnectionId, out var me) || me.Room != roomName) return;

        var text = message.Length > 2000 ? message[..2000] : message;
        await Clients.Group(roomName).SendAsync("chat", new
        {
            from = me.UserId,
            name = me.Name,
            role = me.Role,
            message = text,
            at = DateTime.UtcNow
        });
    }
}
