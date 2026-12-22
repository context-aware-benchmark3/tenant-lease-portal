using Microsoft.EntityFrameworkCore;
using TenantLeasePortal.Data;

namespace TenantLeasePortal.Services;

public class LeaseService
{
    private readonly PortalDbContext _db;

    public LeaseService(PortalDbContext db) => _db = db;

    public Task<Lease?> GetAsync(int leaseId)
    {
        return _db.Leases.AsNoTracking().Include(l => l.Property).Include(l => l.Tenant).FirstOrDefaultAsync(l => l.Id == leaseId);
    }

    public static object ToSummary(Lease lease) => new
    {
        lease.Id,
        lease.Unit,
        lease.UnitType,
        property = lease.Property?.Name,
        lease.MonthlyRent,
        lease.Status,
        lease.EndDate
    };

    public static object ToDetail(Lease lease) => new
    {
        lease.Id,
        lease.Unit,
        lease.UnitType,
        property = lease.Property?.Name,
        address = lease.Property?.Address,
        tenant = lease.Tenant?.FullName,
        tenantEmail = lease.Tenant?.Email,
        tenantPhone = lease.Tenant?.Phone,
        lease.StartDate,
        lease.EndDate,
        lease.MonthlyRent,
        lease.SecurityDeposit,
        lease.AutopayIban,
        lease.CoSigner,
        lease.Status
    };
}
