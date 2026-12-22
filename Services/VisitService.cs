using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TenantLeasePortal.Data;

namespace TenantLeasePortal.Services;

public class VisitService
{
    private readonly PortalDbContext _db;
    private readonly AccessScope _scope;

    public VisitService(PortalDbContext db, AccessScope scope)
    {
        _db = db;
        _scope = scope;
    }

    public async Task<List<object>> ListAsync(ClaimsPrincipal user)
    {
        var visits = await _scope.Visits(user).AsNoTracking().Include(v => v.Request).ThenInclude(r => r!.Lease).OrderBy(v => v.ScheduledFor).ToListAsync();
        return visits.Select(v => (object)new
        {
            v.Id,
            v.RequestId,
            request = v.Request?.Title,
            unit = v.Request?.Lease?.Unit,
            v.Technician,
            v.ScheduledFor,
            v.Status
        }).ToList();
    }

    public Task<int> RescheduleAsync(IReadOnlyCollection<int> visitIds, DateTime scheduledFor)
    {
        return _db.Visits.Where(v => visitIds.Contains(v.Id) && v.Status == "Scheduled").ExecuteUpdateAsync(s => s.SetProperty(v => v.ScheduledFor, scheduledFor));
    }
}
