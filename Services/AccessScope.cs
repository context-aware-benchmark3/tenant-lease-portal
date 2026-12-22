using System.Security.Claims;
using TenantLeasePortal.Data;

namespace TenantLeasePortal.Services;

public static class CurrentUser
{
    public static int UserId(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static bool IsManager(this ClaimsPrincipal user) => user.IsInRole("property_manager");
}

public class AccessScope
{
    private readonly PortalDbContext _db;

    public AccessScope(PortalDbContext db) => _db = db;

    public IQueryable<Lease> Leases(ClaimsPrincipal user)
    {
        var userId = user.UserId();
        return user.IsManager()
            ? _db.Leases.Where(l => l.Property!.ManagerUserId == userId)
            : _db.Leases.Where(l => l.TenantUserId == userId);
    }

    public IQueryable<MaintenanceRequest> Requests(ClaimsPrincipal user)
    {
        var leaseIds = Leases(user).Select(l => l.Id);
        return _db.MaintenanceRequests.Where(r => leaseIds.Contains(r.LeaseId));
    }

    public IQueryable<Visit> Visits(ClaimsPrincipal user)
    {
        var requestIds = Requests(user).Select(r => r.Id);
        return _db.Visits.Where(v => requestIds.Contains(v.RequestId));
    }

    public IQueryable<LeaseDocument> Documents(ClaimsPrincipal user)
    {
        var leaseIds = Leases(user).Select(l => l.Id);
        return _db.Documents.Where(d => leaseIds.Contains(d.LeaseId));
    }

    public IQueryable<Payment> Payments(ClaimsPrincipal user)
    {
        var leaseIds = Leases(user).Select(l => l.Id);
        return _db.Payments.Where(p => leaseIds.Contains(p.LeaseId));
    }
}
