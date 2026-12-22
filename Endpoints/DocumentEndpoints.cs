using System.Security.Claims;
using TenantLeasePortal.Services;

namespace TenantLeasePortal.Endpoints;

public record StatementRequest(int LeaseId, int Year);

public static class DocumentEndpoints
{
    public static void MapDocumentEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");
        api.MapGet("/documents", ListDocuments);
        api.MapGet("/documents/{documentId:int}/download", DownloadDocument);
        api.MapGet("/statements", ListStatements);
        api.MapPost("/statements", RequestStatement);
        api.MapGet("/statements/{jobId:int}/download", DownloadStatement);
    }

    private static async Task<IResult> ListDocuments(ClaimsPrincipal user, DocumentService documents)
    {
        var items = await documents.ListAsync(user);
        return Results.Ok(items.Select(d => new { d.Id, d.LeaseId, d.Title, d.Category, d.FileName, d.CreatedAt }));
    }

    private static async Task<IResult> DownloadDocument(int documentId, DocumentService documents, IConfiguration config)
    {
        var document = await documents.GetAsync(documentId);
        if (document is null)
        {
            return Results.NotFound(new { error = "Document not found." });
        }
        var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(config["Storage:Documents"]!, document.FileName));
        return Results.File(path, "text/plain", document.FileName);
    }

    private static async Task<IResult> ListStatements(ClaimsPrincipal user, StatementService statements)
    {
        var jobs = await statements.ListAsync(user.UserId());
        return Results.Ok(jobs.Select(j => new { j.Id, j.LeaseId, j.Year, j.Status, j.CreatedAt }));
    }

    private static async Task<IResult> RequestStatement(StatementRequest req, ClaimsPrincipal user, StatementService statements)
    {
        var leaseId = req.LeaseId;
        var year = req.Year == 0 ? DateTime.UtcNow.Year : req.Year;
        var job = await statements.QueueAsync(user.UserId(), leaseId, year);
        return Results.Accepted($"/api/statements/{job.Id}/download", new { job.Id, job.LeaseId, job.Year, job.Status });
    }

    private static async Task<IResult> DownloadStatement(int jobId, ClaimsPrincipal user, StatementService statements, IConfiguration config)
    {
        var job = await statements.GetForRequesterAsync(user.UserId(), jobId);
        if (job is null || job.Status != "Ready")
        {
            return Results.NotFound(new { error = "Statement is not available." });
        }
        var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(config["Storage:Exports"]!, job.FileName));
        return Results.File(path, "text/csv", job.FileName);
    }
}
