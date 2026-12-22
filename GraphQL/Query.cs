using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TenantLeasePortal.Data;
using TenantLeasePortal.Services;

namespace TenantLeasePortal.GraphQL;

public record PaymentReceipt(int Id, int LeaseId, int InvoiceId, DateTime PaidOn, decimal Amount, string Method, string CardLast4, string Reference, string PayerName)
{
    public static PaymentReceipt From(Payment p) => new(p.Id, p.LeaseId, p.InvoiceId, p.PaidOn, p.Amount, p.Method, p.CardLast4, p.Reference, p.PayerName);
}

public class Query
{
    public async Task<List<PaymentReceipt>> GetMyPayments(ClaimsPrincipal claimsPrincipal, [Service] AccessScope scope)
    {
        var payments = await scope.Payments(claimsPrincipal).AsNoTracking().OrderByDescending(p => p.PaidOn).ToListAsync();
        return payments.Select(PaymentReceipt.From).ToList();
    }

    public async Task<PaymentReceipt?> GetPayment(int id, [Service] PortalDbContext db)
    {
        var payment = await db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        return payment is null ? null : PaymentReceipt.From(payment);
    }
}
