using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TenantLeasePortal.Services;

namespace TenantLeasePortal.Endpoints;

public static class LeaseEndpoints
{
    public static void MapLeaseEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");
        api.MapGet("/leases", ListLeases);
        api.MapGet("/leases/{leaseId:int}", GetLease);
        api.MapGet("/invoices", ListInvoices);
        api.MapGet("/dashboard", Dashboard);
        api.MapGet("/deposits/{leaseId:int}", GetDeposit);
    }

    private static async Task<IResult> ListLeases(ClaimsPrincipal user, AccessScope scope)
    {
        var leases = await scope.Leases(user).AsNoTracking().Include(l => l.Property).OrderBy(l => l.Id).ToListAsync();
        return Results.Ok(leases.Select(LeaseService.ToSummary));
    }

    private static async Task<IResult> GetLease(int leaseId, LeaseService leases)
    {
        var lease = await leases.GetAsync(leaseId);
        if (lease is null)
        {
            return Results.NotFound(new { error = "Lease not found." });
        }
        return Results.Ok(LeaseService.ToDetail(lease));
    }

    private static async Task<IResult> ListInvoices([FromQuery] int leaseId, InvoiceService invoices)
    {
        var items = await invoices.ListForLeaseAsync(leaseId);
        return Results.Ok(items.Select(i => new { i.Id, i.LeaseId, i.Period, i.Amount, i.LateFee, total = i.Amount + i.LateFee, i.DueDate, i.Status }));
    }

    private static async Task<IResult> Dashboard(HttpContext http, ClaimsPrincipal user, AccessScope scope, LedgerService ledger)
    {
        var selected = http.Request.Cookies["activeLease"];
        var leases = await scope.Leases(user).AsNoTracking().Include(l => l.Property).OrderBy(l => l.Id).ToListAsync();
        var leaseId = int.TryParse(selected, out var parsed) ? parsed : leases.Select(l => l.Id).FirstOrDefault();
        var entries = await ledger.ForLeaseAsync(leaseId);
        var balance = entries.Sum(e => e.Charge - e.Credit);
        return Results.Ok(new
        {
            activeLeaseId = leaseId,
            leases = leases.Select(LeaseService.ToSummary),
            balance,
            entries = entries.Select(e => new { e.Id, e.Date, e.Description, e.Charge, e.Credit })
        });
    }

    private static async Task<IResult> GetDeposit(int leaseId, EscrowClient escrow)
    {
        var status = await escrow.GetStatusAsync(leaseId);
        if (status is null)
        {
            return Results.NotFound(new { error = "No escrow account for this lease." });
        }
        return Results.Ok(status);
    }
}
