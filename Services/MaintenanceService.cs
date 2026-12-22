using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TenantLeasePortal.Data;

namespace TenantLeasePortal.Services;

public record NewRequest(int LeaseId, string Title, string Description, string AccessInstructions, string Priority);

public class MaintenanceService
{
    private readonly PortalDbContext _db;
    private readonly AccessScope _scope;

    public MaintenanceService(PortalDbContext db, AccessScope scope)
    {
        _db = db;
        _scope = scope;
    }

    public Task<List<MaintenanceRequest>> ListAsync(ClaimsPrincipal user)
    {
        return _scope.Requests(user).AsNoTracking().Include(r => r.Lease).ThenInclude(l => l!.Property).OrderByDescending(r => r.CreatedAt).ToListAsync();
    }

    public Task<MaintenanceRequest?> GetForUserAsync(ClaimsPrincipal user, int requestId)
    {
        return _scope.Requests(user).AsNoTracking().Include(r => r.Lease).ThenInclude(l => l!.Property).Include(r => r.Visits).FirstOrDefaultAsync(r => r.Id == requestId);
    }

    public async Task<MaintenanceRequest?> CreateAsync(ClaimsPrincipal user, NewRequest input)
    {
        var leaseAllowed = await _scope.Leases(user).AnyAsync(l => l.Id == input.LeaseId);
        if (!leaseAllowed)
        {
            return null;
        }
        var request = new MaintenanceRequest
        {
            LeaseId = input.LeaseId,
            Title = input.Title.Trim(),
            Description = input.Description.Trim(),
            AccessInstructions = input.AccessInstructions.Trim(),
            Priority = string.IsNullOrWhiteSpace(input.Priority) ? "Normal" : input.Priority,
            Status = "Open",
            CreatedAt = DateTime.UtcNow
        };
        _db.MaintenanceRequests.Add(request);
        await _db.SaveChangesAsync();
        return request;
    }

    public async Task<MaintenanceRequest?> CancelAsync(int requestId)
    {
        var request = await _db.MaintenanceRequests.Include(r => r.Visits).FirstOrDefaultAsync(r => r.Id == requestId);
        if (request is null)
        {
            return null;
        }
        if (request.Status is "Completed" or "Cancelled")
        {
            return request;
        }
        request.Status = "Cancelled";
        foreach (var visit in request.Visits.Where(v => v.Status == "Scheduled"))
        {
            visit.Status = "Cancelled";
        }
        await _db.SaveChangesAsync();
        return request;
    }

    public Task<List<Attachment>> AttachmentsForAsync(int requestId)
    {
        return _db.Attachments.AsNoTracking().Where(a => a.RequestId == requestId).OrderBy(a => a.Id).ToListAsync();
    }

    public Task<Attachment?> GetAttachmentAsync(int attachmentId)
    {
        return _db.Attachments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == attachmentId);
    }

    public static object ToView(MaintenanceRequest r) => new
    {
        r.Id,
        r.LeaseId,
        unit = r.Lease?.Unit,
        property = r.Lease?.Property?.Name,
        r.Title,
        r.Description,
        r.AccessInstructions,
        r.Priority,
        r.Status,
        r.CreatedAt,
        visits = r.Visits.Select(v => new { v.Id, v.Technician, v.ScheduledFor, v.Status })
    };
}
