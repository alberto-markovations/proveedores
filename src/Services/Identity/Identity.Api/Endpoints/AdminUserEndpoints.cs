using System.Net.Mail;
using Identity.Api.Data;
using Identity.Api.Domain;
using Identity.Api.Services;
using Markovations.Proveedores.BuildingBlocks.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Endpoints;

public sealed record CreateProviderUserRequest(string Email, string FullName, Guid ProviderId, string? Language);

/// <summary>The temporary password is returned once so the super user can hand it to the provider.</summary>
public sealed record CreatedUserResponse(UserDto User, string TemporaryPassword);

/// <summary>Markovations super-user operations: provider accounts are only created here.</summary>
public static class AdminUserEndpoints
{
    public static IEndpointRouteBuilder MapAdminUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identity/admin/users")
            .WithTags("Admin users")
            .RequireAuthorization(Policies.SuperUser);

        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateProviderUserAsync);
        group.MapPost("/{id:guid}/reset-password", ResetPasswordAsync);
        group.MapPost("/{id:guid}/deactivate", (Guid id, HttpContext http, IdentityDb db) => SetActiveAsync(id, false, http, db));
        group.MapPost("/{id:guid}/activate", (Guid id, HttpContext http, IdentityDb db) => SetActiveAsync(id, true, http, db));

        return app;
    }

    private static async Task<IResult> ListAsync(Guid? providerId, IdentityDb db)
    {
        var query = db.Users.AsNoTracking();
        if (providerId is { } pid)
        {
            query = query.Where(u => u.ProviderId == pid);
        }

        var users = await query.OrderBy(u => u.Email).ToListAsync();
        return Results.Ok(users.Select(UserDto.From));
    }

    private static async Task<IResult> CreateProviderUserAsync(
        CreateProviderUserRequest request, HttpContext http, IdentityDb db, IPasswordHasher<User> hasher)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Email) || !MailAddress.TryCreate(request.Email.Trim(), out _))
            errors["email"] = ["validation.email"];
        if (string.IsNullOrWhiteSpace(request.FullName))
            errors["fullName"] = ["validation.required"];
        if (request.ProviderId == Guid.Empty)
            errors["providerId"] = ["validation.required"];
        if (request.Language is not null and not ("es" or "en"))
            errors["language"] = ["language.unsupported"];
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var normalized = User.Normalize(request.Email);
        if (await db.Users.AnyAsync(u => u.NormalizedEmail == normalized))
        {
            return AuthEndpoints.CodedProblem(StatusCodes.Status409Conflict, "user.emailTaken", "A user with this email already exists.");
        }

        var temporaryPassword = PasswordPolicy.GenerateTemporary();
        var user = new User
        {
            Email = request.Email.Trim(),
            NormalizedEmail = normalized,
            FullName = request.FullName.Trim(),
            Role = Roles.ProviderUser,
            ProviderId = request.ProviderId,
            PreferredLanguage = request.Language ?? "es",
            MustChangePassword = true,
            CreatedBy = http.User.GetUserId(),
        };
        user.PasswordHash = hasher.HashPassword(user, temporaryPassword);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return Results.Created($"/api/identity/admin/users/{user.Id}", new CreatedUserResponse(UserDto.From(user), temporaryPassword));
    }

    private static async Task<IResult> ResetPasswordAsync(Guid id, IdentityDb db, IPasswordHasher<User> hasher)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null)
        {
            return Results.NotFound();
        }

        var temporaryPassword = PasswordPolicy.GenerateTemporary();
        user.PasswordHash = hasher.HashPassword(user, temporaryPassword);
        user.MustChangePassword = true;
        user.FailedLoginCount = 0;
        user.LockoutEndUtc = null;
        await db.SaveChangesAsync();

        return Results.Ok(new CreatedUserResponse(UserDto.From(user), temporaryPassword));
    }

    private static async Task<IResult> SetActiveAsync(Guid id, bool active, HttpContext http, IdentityDb db)
    {
        if (id == http.User.GetUserId())
        {
            return AuthEndpoints.CodedProblem(StatusCodes.Status400BadRequest, "user.cannotChangeSelf", "You cannot deactivate your own account.");
        }

        var user = await db.Users.FindAsync(id);
        if (user is null)
        {
            return Results.NotFound();
        }

        user.IsActive = active;
        await db.SaveChangesAsync();
        return Results.Ok(UserDto.From(user));
    }
}
