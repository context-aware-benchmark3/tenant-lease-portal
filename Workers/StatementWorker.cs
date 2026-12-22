using System.Globalization;
using System.Text;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using TenantLeasePortal.Data;

namespace TenantLeasePortal.Workers;

public class StatementWorker : BackgroundService
{
    private readonly Channel<int> _queue;
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _config;
    private readonly ILogger<StatementWorker> _logger;

    public StatementWorker(Channel<int> queue, IServiceScopeFactory scopes, IConfiguration config, ILogger<StatementWorker> logger)
    {
        _queue = queue;
        _scopes = scopes;
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var jobId in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessAsync(jobId, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Statement job {JobId} failed", jobId);
            }
        }
    }

    private async Task ProcessAsync(int jobId, CancellationToken token)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var job = await db.StatementJobs.FirstOrDefaultAsync(j => j.Id == jobId, token);
        if (job is null)
        {
            return;
        }
        var payments = await db.Payments.AsNoTracking().Where(p => p.LeaseId == job.LeaseId).OrderBy(p => p.PaidOn).ToListAsync(token);
        var lines = new StringBuilder();
        lines.AppendLine($"Harborview Residential annual rent statement,lease {job.LeaseId},{job.Year}");
        lines.AppendLine("payment_id,paid_on,payer,amount,method,card_last4,reference");
        foreach (var p in payments.Where(p => p.PaidOn.Year == job.Year))
        {
            lines.AppendLine(string.Join(",", p.Id, p.PaidOn.ToString("yyyy-MM-dd"), p.PayerName, p.Amount.ToString("0.00", CultureInfo.InvariantCulture), p.Method, p.CardLast4, p.Reference));
        }
        var folder = _config["Storage:Exports"]!;
        Directory.CreateDirectory(folder);
        var fileName = $"statement-{job.Id}-lease-{job.LeaseId}-{job.Year}.csv";
        await File.WriteAllTextAsync(System.IO.Path.Combine(folder, fileName), lines.ToString(), token);
        job.FileName = fileName;
        job.Status = "Ready";
        await db.SaveChangesAsync(token);
    }
}
