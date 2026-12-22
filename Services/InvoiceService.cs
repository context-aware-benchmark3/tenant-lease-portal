using Microsoft.EntityFrameworkCore;
using TenantLeasePortal.Data;

namespace TenantLeasePortal.Services;

public class InvoiceService
{
    private readonly PortalDbContext _db;

    public InvoiceService(PortalDbContext db) => _db = db;

    public Task<List<RentInvoice>> ListForLeaseAsync(int leaseId)
    {
        return _db.RentInvoices.AsNoTracking().Where(i => i.LeaseId == leaseId).OrderByDescending(i => i.DueDate).ToListAsync();
    }
}
