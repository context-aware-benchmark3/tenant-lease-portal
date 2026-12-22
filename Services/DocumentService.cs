using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TenantLeasePortal.Data;

namespace TenantLeasePortal.Services;

public class DocumentService
{
    private readonly PortalDbContext _db;
    private readonly AccessScope _scope;

    public DocumentService(PortalDbContext db, AccessScope scope)
    {
        _db = db;
        _scope = scope;
    }

    public Task<List<LeaseDocument>> ListAsync(ClaimsPrincipal user)
    {
        return _scope.Documents(user).AsNoTracking().OrderBy(d => d.LeaseId).ThenBy(d => d.Id).ToListAsync();
    }

    public Task<LeaseDocument?> GetAsync(int documentId)
    {
        return _db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentId);
    }
}
