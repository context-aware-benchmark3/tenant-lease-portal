using Microsoft.EntityFrameworkCore;

namespace TenantLeasePortal.Data;

public class PortalDbContext : DbContext
{
    public PortalDbContext(DbContextOptions<PortalDbContext> options) : base(options)
    {
    }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<Lease> Leases => Set<Lease>();
    public DbSet<RentInvoice> RentInvoices => Set<RentInvoice>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<LeaseDocument> Documents => Set<LeaseDocument>();
    public DbSet<StatementJob> StatementJobs => Set<StatementJob>();
    public DbSet<EscrowAccount> EscrowAccounts => Set<EscrowAccount>();
    public DbSet<EscrowDeduction> EscrowDeductions => Set<EscrowDeduction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<Property>().HasOne(p => p.Manager).WithMany().HasForeignKey(p => p.ManagerUserId);
        modelBuilder.Entity<Lease>().HasOne(l => l.Tenant).WithMany().HasForeignKey(l => l.TenantUserId);
        modelBuilder.Entity<Lease>().HasOne(l => l.Property).WithMany().HasForeignKey(l => l.PropertyId);
        modelBuilder.Entity<MaintenanceRequest>().HasOne(r => r.Lease).WithMany().HasForeignKey(r => r.LeaseId);
        modelBuilder.Entity<Visit>().HasOne(v => v.Request).WithMany(r => r.Visits).HasForeignKey(v => v.RequestId);
        modelBuilder.Entity<EscrowAccount>().HasMany(a => a.Deductions).WithOne().HasForeignKey(d => d.EscrowAccountId);
    }
}
