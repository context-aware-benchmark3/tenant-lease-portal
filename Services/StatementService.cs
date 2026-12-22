using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using TenantLeasePortal.Data;

namespace TenantLeasePortal.Services;

public class StatementService
{
    private readonly PortalDbContext _db;
    private readonly Channel<int> _queue;

    public StatementService(PortalDbContext db, Channel<int> queue)
    {
        _db = db;
        _queue = queue;
    }

    public async Task<StatementJob> QueueAsync(int requestedByUserId, int leaseId, int year)
    {
        var job = new StatementJob
        {
            RequestedByUserId = requestedByUserId,
            LeaseId = leaseId,
            Year = year,
            Status = "Queued",
            CreatedAt = DateTime.UtcNow
        };
        _db.StatementJobs.Add(job);
        await _db.SaveChangesAsync();
        await _queue.Writer.WriteAsync(job.Id);
        return job;
    }

    public Task<List<StatementJob>> ListAsync(int userId)
    {
        return _db.StatementJobs.AsNoTracking().Where(j => j.RequestedByUserId == userId).OrderByDescending(j => j.Id).ToListAsync();
    }

    public Task<StatementJob?> GetForRequesterAsync(int userId, int jobId)
    {
        return _db.StatementJobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == jobId && j.RequestedByUserId == userId);
    }
}
