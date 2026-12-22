using System.Security.Claims;
using TenantLeasePortal.Services;

namespace TenantLeasePortal.Endpoints;

public record RescheduleRequest(List<int> VisitIds, DateTime ScheduledFor);

public static class MaintenanceEndpoints
{
    public static void MapMaintenanceEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");
        api.MapGet("/maintenance", ListRequests);
        api.MapPost("/maintenance", CreateRequest);
        api.MapGet("/maintenance/{requestId:int}", GetRequest);
        api.MapPost("/maintenance/{requestId:int}/cancel", CancelRequest);
        api.MapGet("/maintenance/{requestId:int}/attachments", ListAttachments);
        api.MapGet("/maintenance/{requestId:int}/attachments/{attachmentId:int}", DownloadAttachment);
        api.MapGet("/visits", ListVisits);
        api.MapPost("/visits/reschedule", RescheduleVisits);
    }

    private static async Task<IResult> ListRequests(ClaimsPrincipal user, MaintenanceService maintenance)
    {
        var requests = await maintenance.ListAsync(user);
        return Results.Ok(requests.Select(MaintenanceService.ToView));
    }

    private static async Task<IResult> CreateRequest(NewRequest req, ClaimsPrincipal user, MaintenanceService maintenance)
    {
        if (string.IsNullOrWhiteSpace(req.Title))
        {
            return Results.BadRequest(new { error = "A title is required." });
        }
        var created = await maintenance.CreateAsync(user, req);
        if (created is null)
        {
            return Results.BadRequest(new { error = "Select one of your leases." });
        }
        return Results.Ok(new { created.Id, created.Status });
    }

    private static async Task<IResult> GetRequest(int requestId, ClaimsPrincipal user, MaintenanceService maintenance)
    {
        var request = await maintenance.GetForUserAsync(user, requestId);
        if (request is null)
        {
            return Results.NotFound(new { error = "Request not found." });
        }
        return Results.Ok(MaintenanceService.ToView(request));
    }

    private static async Task<IResult> CancelRequest(int requestId, MaintenanceService maintenance)
    {
        var request = await maintenance.CancelAsync(requestId);
        if (request is null)
        {
            return Results.NotFound(new { error = "Request not found." });
        }
        return Results.Ok(new { request.Id, request.Title, request.Status });
    }

    private static async Task<IResult> ListAttachments(int requestId, ClaimsPrincipal user, MaintenanceService maintenance)
    {
        var request = await maintenance.GetForUserAsync(user, requestId);
        if (request is null)
        {
            return Results.NotFound(new { error = "Request not found." });
        }
        var attachments = await maintenance.AttachmentsForAsync(request.Id);
        return Results.Ok(attachments.Select(a => new { a.Id, a.RequestId, a.FileName, a.UploadedAt }));
    }

    private static async Task<IResult> DownloadAttachment(int requestId, int attachmentId, ClaimsPrincipal user, MaintenanceService maintenance, IConfiguration config)
    {
        var request = await maintenance.GetForUserAsync(user, requestId);
        if (request is null)
        {
            return Results.NotFound(new { error = "Request not found." });
        }
        var attachment = await maintenance.GetAttachmentAsync(attachmentId);
        if (attachment is null)
        {
            return Results.NotFound(new { error = "Attachment not found." });
        }
        var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(config["Storage:Attachments"]!, attachment.StoredName));
        return Results.File(path, attachment.ContentType, attachment.FileName);
    }

    private static async Task<IResult> ListVisits(ClaimsPrincipal user, VisitService visits)
    {
        return Results.Ok(await visits.ListAsync(user));
    }

    private static async Task<IResult> RescheduleVisits(RescheduleRequest req, VisitService visits)
    {
        var visitIds = req.VisitIds ?? new List<int>();
        if (visitIds.Count == 0 || req.ScheduledFor <= DateTime.Now)
        {
            return Results.BadRequest(new { error = "Choose at least one visit and a future date." });
        }
        var updated = await visits.RescheduleAsync(visitIds, req.ScheduledFor);
        return Results.Ok(new { updated, scheduledFor = req.ScheduledFor });
    }
}
