using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TenantLeasePortal.Data;
using TenantLeasePortal.Services;

namespace TenantLeasePortal.Hubs;

public class MaintenanceHub : Hub
{
    private const string ActiveRequestKey = "activeRequest";
    private readonly PortalDbContext _db;

    public MaintenanceHub(PortalDbContext db) => _db = db;

    public async Task JoinRequest(int requestId)
    {
        var history = await _db.ChatMessages.AsNoTracking().Where(m => m.RequestId == requestId).OrderBy(m => m.Id).ToListAsync();
        if (Context.Items.TryGetValue(ActiveRequestKey, out var previous) && previous is int previousId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, RoomName(previousId));
        }
        await Groups.AddToGroupAsync(Context.ConnectionId, RoomName(requestId));
        Context.Items[ActiveRequestKey] = requestId;
        await Clients.Caller.SendAsync("History", history.Select(ToView));
    }

    public async Task SendMessage(string body)
    {
        if (!Context.Items.TryGetValue(ActiveRequestKey, out var value) || value is not int requestId || string.IsNullOrWhiteSpace(body))
        {
            return;
        }
        var user = Context.User!;
        var message = new ChatMessage
        {
            RequestId = requestId,
            SenderUserId = user.UserId(),
            SenderName = user.Identity?.Name ?? "",
            Body = body.Trim(),
            SentAt = DateTime.UtcNow
        };
        _db.ChatMessages.Add(message);
        await _db.SaveChangesAsync();
        await Clients.Group(RoomName(requestId)).SendAsync("Message", ToView(message));
    }

    private static string RoomName(int requestId) => $"request-{requestId}";

    private static object ToView(ChatMessage m) => new { m.Id, m.RequestId, m.SenderName, m.Body, m.SentAt };
}
