using Microsoft.EntityFrameworkCore;
using TenantLeasePortal.Data;
using TenantLeasePortal.Services;

namespace TenantLeasePortal.Escrow;

public static class EscrowServiceEndpoints
{
    public static void MapEscrowService(this WebApplication app, string host)
    {
        app.MapGet("/escrow/{leaseId:int}", GetEscrow).RequireHost(host).AllowAnonymous().AddEndpointFilter(RequireServiceKey);
    }

    private static async ValueTask<object?> RequireServiceKey(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var config = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var presented = context.HttpContext.Request.Headers["X-Service-Key"].ToString();
        if (string.IsNullOrEmpty(presented) || presented != config["Escrow:ServiceKey"])
        {
            return Results.Unauthorized();
        }
        return await next(context);
    }

    private static async Task<IResult> GetEscrow(int leaseId, PortalDbContext db)
    {
        var account = await db.EscrowAccounts.AsNoTracking().Include(a => a.Deductions).FirstOrDefaultAsync(a => a.LeaseId == leaseId);
        if (account is null)
        {
            return Results.NotFound();
        }
        return Results.Ok(new EscrowStatus(account.LeaseId, account.Bank, account.AccountReference, account.Held, account.InterestAccrued, account.HeldSince, account.Deductions.Select(d => new EscrowDeductionView(d.Description, d.Amount)).ToList()));
    }
}
