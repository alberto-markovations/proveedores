using Documents.Api.Data;
using Documents.Api.Domain;
using Documents.Api.Storage;
using Markovations.Proveedores.BuildingBlocks.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Documents.Api.Endpoints;

public sealed record DocumentDto(
    Guid Id, Guid ProviderId, DocumentType DocumentType, string FileName, string ContentType, long SizeBytes,
    DateOnly? ExpiresOn, DocumentStatus Status, string? ReviewComment, DateTimeOffset? ReviewedUtc, DateTimeOffset UploadedUtc)
{
    public static DocumentDto From(ProviderDocument d) => new(
        d.Id, d.ProviderId, d.DocumentType, d.FileName, d.ContentType, d.SizeBytes,
        d.ExpiresOn, d.Status, d.ReviewComment, d.ReviewedUtc, d.UploadedUtc);
}

public sealed record ReviewRequest(DocumentStatus Status, string? Comment);

public static class DocumentEndpoints
{
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/documents").WithTags("Documents").RequireAuthorization(Policies.PortalUser);

        group.MapGet("/providers/{providerId:guid}", ListForProviderAsync);
        group.MapPost("/providers/{providerId:guid}", UploadAsync)
            .DisableAntiforgery() // bearer-token API, no cookies
            .WithMetadata(new RequestSizeLimitAttribute(UploadRules.MaxSizeBytes + 1024 * 1024));
        group.MapGet("/{id:guid}/content", DownloadAsync);
        group.MapDelete("/{id:guid}", DeleteAsync);

        var admin = app.MapGroup("/api/documents/admin").WithTags("Admin documents").RequireAuthorization(Policies.SuperUser);
        admin.MapGet("/pending", ListPendingAsync);
        admin.MapPost("/{id:guid}/review", ReviewAsync);

        return app;
    }

    private static IResult Coded(int status, string code, string title) =>
        Results.Problem(statusCode: status, title: title, extensions: new Dictionary<string, object?> { ["code"] = code });

    private static async Task<IResult> ListForProviderAsync(Guid providerId, HttpContext http, DocumentsDb db)
    {
        if (!http.User.CanAccessProvider(providerId)) return Results.Forbid();

        var docs = await db.Documents.AsNoTracking()
            .Where(d => d.ProviderId == providerId)
            .OrderByDescending(d => d.UploadedUtc)
            .ToListAsync();
        return Results.Ok(docs.Select(DocumentDto.From));
    }

    private static async Task<IResult> UploadAsync(
        Guid providerId,
        [FromForm] IFormFile file,
        [FromForm] DocumentType documentType,
        [FromForm] DateOnly? expiresOn,
        HttpContext http, DocumentsDb db, IDocumentStorage storage, CancellationToken ct)
    {
        if (!http.User.CanAccessProvider(providerId)) return Results.Forbid();

        var header = new byte[8];
        int read;
        await using (var peek = file.OpenReadStream())
        {
            read = await peek.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        }

        var (contentType, error) = UploadRules.Check(file.FileName, file.Length, header.AsSpan(0, read));
        if (error is not null) return Coded(StatusCodes.Status400BadRequest, error, "The file was rejected.");

        var document = new ProviderDocument
        {
            ProviderId = providerId,
            DocumentType = documentType,
            FileName = Path.GetFileName(file.FileName),
            ContentType = contentType!,
            SizeBytes = file.Length,
            ExpiresOn = expiresOn,
            UploadedBy = http.User.GetUserId(),
        };
        document.BlobName = $"{providerId}/{document.Id}/{UploadRules.SafeFileName(file.FileName)}";

        await using (var content = file.OpenReadStream())
        {
            await storage.UploadAsync(document.BlobName, content, document.ContentType, ct);
        }

        db.Documents.Add(document);
        await db.SaveChangesAsync(ct);

        return Results.Created($"/api/documents/{document.Id}", DocumentDto.From(document));
    }

    private static async Task<IResult> DownloadAsync(Guid id, HttpContext http, DocumentsDb db, IDocumentStorage storage, CancellationToken ct)
    {
        var doc = await db.Documents.AsNoTracking().SingleOrDefaultAsync(d => d.Id == id, ct);
        if (doc is null) return Results.NotFound();
        if (!http.User.CanAccessProvider(doc.ProviderId)) return Results.Forbid();

        var stream = await storage.OpenReadAsync(doc.BlobName, ct);
        return stream is null ? Results.NotFound() : Results.File(stream, doc.ContentType, doc.FileName);
    }

    private static async Task<IResult> DeleteAsync(Guid id, HttpContext http, DocumentsDb db, IDocumentStorage storage, CancellationToken ct)
    {
        var doc = await db.Documents.SingleOrDefaultAsync(d => d.Id == id, ct);
        if (doc is null) return Results.NotFound();
        if (!http.User.CanAccessProvider(doc.ProviderId)) return Results.Forbid();

        // Providers may only remove documents that have not been approved yet.
        if (!http.User.IsSuperUser() && doc.Status == DocumentStatus.Approved)
        {
            return Coded(StatusCodes.Status409Conflict, "document.alreadyApproved", "Approved documents cannot be deleted.");
        }

        db.Documents.Remove(doc);
        await db.SaveChangesAsync(ct);
        await storage.DeleteAsync(doc.BlobName, ct);
        return Results.NoContent();
    }

    private static async Task<IResult> ListPendingAsync(DocumentsDb db)
    {
        var docs = await db.Documents.AsNoTracking()
            .Where(d => d.Status == DocumentStatus.PendingReview)
            .OrderBy(d => d.UploadedUtc)
            .Take(200)
            .ToListAsync();
        return Results.Ok(docs.Select(DocumentDto.From));
    }

    private static async Task<IResult> ReviewAsync(Guid id, ReviewRequest request, HttpContext http, DocumentsDb db, TimeProvider clock)
    {
        if (request.Status == DocumentStatus.PendingReview || !Enum.IsDefined(request.Status))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["validation.invalid"] });
        }
        if (request.Status == DocumentStatus.Rejected && string.IsNullOrWhiteSpace(request.Comment))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["comment"] = ["document.rejectionNeedsComment"] });
        }

        var doc = await db.Documents.FindAsync(id);
        if (doc is null) return Results.NotFound();

        doc.Status = request.Status;
        doc.ReviewComment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
        doc.ReviewedBy = http.User.GetUserId();
        doc.ReviewedUtc = clock.GetUtcNow();
        await db.SaveChangesAsync();

        return Results.Ok(DocumentDto.From(doc));
    }
}
