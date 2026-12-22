using System.Threading.Channels;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TenantLeasePortal.Data;
using TenantLeasePortal.Endpoints;
using TenantLeasePortal.Escrow;
using TenantLeasePortal.GraphQL;
using TenantLeasePortal.Hubs;
using TenantLeasePortal.Services;
using TenantLeasePortal.Workers;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.WebHost.UseUrls(config["Hosting:PortalUrl"]!, config["Hosting:EscrowUrl"]!);

Directory.CreateDirectory("App_Data");
Directory.CreateDirectory(config["Storage:Exports"]!);

builder.Services.AddDbContext<PortalDbContext>(o => o.UseSqlite(config.GetConnectionString("Portal")));
builder.Services.AddScoped<AccessScope>();
builder.Services.AddScoped<LeaseService>();
builder.Services.AddScoped<InvoiceService>();
builder.Services.AddScoped<LedgerService>();
builder.Services.AddScoped<MaintenanceService>();
builder.Services.AddScoped<VisitService>();
builder.Services.AddScoped<DocumentService>();
builder.Services.AddScoped<StatementService>();
builder.Services.AddSingleton(Channel.CreateUnbounded<int>());
builder.Services.AddHostedService<StatementWorker>();
builder.Services.AddHttpClient<EscrowClient>(c =>
{
    c.BaseAddress = new Uri(config["Escrow:BaseUrl"]!);
    c.DefaultRequestHeaders.Add("X-Service-Key", config["Escrow:ServiceKey"]);
});
builder.Services.AddSignalR();
builder.Services.AddGraphQLServer().AddQueryType<Query>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = "hv_session";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
    db.Database.EnsureDeleted();
    db.Database.EnsureCreated();
    Seeder.Run(db);
}

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Redirect("/login.html")).AllowAnonymous();
app.MapAuthEndpoints();
app.MapLeaseEndpoints();
app.MapMaintenanceEndpoints();
app.MapDocumentEndpoints();
app.MapHub<MaintenanceHub>("/hubs/maintenance");
app.MapGraphQL("/api/graphql");
app.MapEscrowService(config["Escrow:Host"]!);

app.Run();
