using Microsoft.EntityFrameworkCore;
using TenantLeasePortal.Data;

namespace TenantLeasePortal.Services;

public class LedgerService
{
    private readonly PortalDbContext _db;

    public LedgerService(PortalDbContext db) => _db = db;

    public Task<List<LedgerEntry>> ForLeaseAsync(int leaseId)
    {
        return _db.LedgerEntries.AsNoTracking().Where(e => e.LeaseId == leaseId).OrderBy(e => e.Date).ThenBy(e => e.Id).ToListAsync();
    }
}
