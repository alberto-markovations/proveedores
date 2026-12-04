using Markovations.Proveedores.BuildingBlocks.Auth;
using Markovations.Proveedores.BuildingBlocks.Hosting;
using Microsoft.EntityFrameworkCore;
using Providers.Api.Data;
using Providers.Api.Domain;
using static Providers.Api.Endpoints.ProviderValidation;

namespace Providers.Api.Endpoints;

public static class ProviderEndpoints
{
    public static IEndpointRouteBuilder MapProviderEndpoints(this IEndpointRouteBuilder app)
    {
        // Provider users: their own company
        var me = app.MapGroup("/api/providers/me").WithTags("My provider").RequireAuthorization(Policies.PortalUser);
        me.MapGet("/", GetMineAsync);
        me.MapPut("/", UpdateMineAsync);

        // Any portal user, scoped by provider access
        app.MapGet("/api/providers/{id:guid}", GetByIdAsync).WithTags("Providers").RequireAuthorization(Policies.PortalUser);

        // Markovations super users
        var admin = app.MapGroup("/api/providers/admin").WithTags("Admin providers").RequireAuthorization(Policies.SuperUser);
        admin.MapGet("/", ListAsync);
        admin.MapPost("/", CreateAsync);
        admin.MapPut("/{id:guid}", AdminUpdateAsync);
        admin.MapPost("/{id:guid}/status", ChangeStatusAsync);

        return app;
    }

    private static async Task<IResult> GetMineAsync(HttpContext http, ProvidersDb db)
    {
        if (http.User.GetProviderId() is not { } providerId) return Results.NotFound();
        var provider = await db.Providers.FindAsync(providerId);
        return provider is null ? Results.NotFound() : Results.Ok(ProviderDto.From(provider, includeInternal: false));
    }

    private static async Task<IResult> UpdateMineAsync(UpdateProfileRequest request, HttpContext http, ProvidersDb db, TimeProvider clock)
    {
        if (http.User.GetProviderId() is not { } providerId) return Results.NotFound();
        if (Validate(request).ToValidationProblem() is { } problem) return problem;

        var p = await db.Providers.FindAsync(providerId);
        if (p is null) return Results.NotFound();

        p.TradeName = Clean(request.TradeName);
        p.Address = Clean(request.Address);
        p.City = Clean(request.City);
        p.ContactName = request.ContactName.Trim();
        p.ContactEmail = request.ContactEmail.Trim();
        p.ContactPhone = Clean(request.ContactPhone);
        p.Website = Clean(request.Website);
        p.BankName = Clean(request.BankName);
        p.BankAccountNumber = Clean(request.BankAccountNumber);
        p.BankInterbankCode = Clean(request.BankInterbankCode);
        p.BankAccountCurrency = Clean(request.BankAccountCurrency)?.ToUpperInvariant();
        p.UpdatedUtc = clock.GetUtcNow();
        await db.SaveChangesAsync();

        return Results.Ok(ProviderDto.From(p, includeInternal: false));
    }

    private static async Task<IResult> GetByIdAsync(Guid id, HttpContext http, ProvidersDb db)
    {
        if (!http.User.CanAccessProvider(id)) return Results.Forbid();
        var provider = await db.Providers.FindAsync(id);
        return provider is null ? Results.NotFound() : Results.Ok(ProviderDto.From(provider, http.User.IsSuperUser()));
    }

    private static async Task<IResult> ListAsync(string? search, ProviderStatus? status, int? page, int? pageSize, ProvidersDb db)
    {
        var (p, size) = Paging.Normalize(page, pageSize);
        var query = db.Providers.AsNoTracking();

        if (status is { } s) query = query.Where(x => x.Status == s);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.LegalName.Contains(term) || (x.TradeName != null && x.TradeName.Contains(term)) || x.TaxId.Contains(term));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(x => x.LegalName)
            .Skip((p - 1) * size).Take(size)
            .Select(x => new ProviderSummaryDto(x.Id, x.LegalName, x.TradeName, x.TaxId, x.Country, x.Status, x.CreatedUtc))
            .ToListAsync();

        return Results.Ok(new PagedResult<ProviderSummaryDto>(items, total, p, size));
    }

    private static async Task<IResult> CreateAsync(CreateProviderRequest request, HttpContext http, ProvidersDb db)
    {
        if (Validate(request).ToValidationProblem() is { } problem) return problem;

        var country = NormalizeCountry(request.Country);
        var taxId = request.TaxId.Trim();
        if (await db.Providers.AnyAsync(x => x.Country == country && x.TaxId == taxId))
        {
            return TaxIdTaken();
        }

        var provider = new Provider
        {
            LegalName = request.LegalName.Trim(),
            TradeName = Clean(request.TradeName),
            TaxId = taxId,
            Country = country,
            Category = Clean(request.Category),
            ContactName = request.ContactName.Trim(),
            ContactEmail = request.ContactEmail.Trim(),
            ContactPhone = Clean(request.ContactPhone),
            InternalNotes = Clean(request.InternalNotes),
            CreatedBy = http.User.GetUserId(),
        };
        db.Providers.Add(provider);
        await db.SaveChangesAsync();

        return Results.Created($"/api/providers/{provider.Id}", ProviderDto.From(provider, includeInternal: true));
    }

    private static async Task<IResult> AdminUpdateAsync(Guid id, AdminUpdateProviderRequest request, ProvidersDb db, TimeProvider clock)
    {
        if (Validate(request).ToValidationProblem() is { } problem) return problem;

        var p = await db.Providers.FindAsync(id);
        if (p is null) return Results.NotFound();

        var country = NormalizeCountry(request.Country);
        var taxId = request.TaxId.Trim();
        if (await db.Providers.AnyAsync(x => x.Id != id && x.Country == country && x.TaxId == taxId))
        {
            return TaxIdTaken();
        }

        p.LegalName = request.LegalName.Trim();
        p.TradeName = Clean(request.TradeName);
        p.TaxId = taxId;
        p.Country = country;
        p.Category = Clean(request.Category);
        p.InternalNotes = Clean(request.InternalNotes);
        p.UpdatedUtc = clock.GetUtcNow();
        await db.SaveChangesAsync();

        return Results.Ok(ProviderDto.From(p, includeInternal: true));
    }

    private static async Task<IResult> ChangeStatusAsync(Guid id, ChangeStatusRequest request, ProvidersDb db, TimeProvider clock)
    {
        if (!Enum.IsDefined(request.Status))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["validation.invalid"] });
        }

        var p = await db.Providers.FindAsync(id);
        if (p is null) return Results.NotFound();

        p.Status = request.Status;
        p.UpdatedUtc = clock.GetUtcNow();
        await db.SaveChangesAsync();
        return Results.Ok(ProviderDto.From(p, includeInternal: true));
    }

    private static IResult TaxIdTaken() => Results.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "A provider with this tax ID already exists.",
        extensions: new Dictionary<string, object?> { ["code"] = "provider.taxIdTaken" });
}
