using Identity.Api.Data;
using Identity.Api.Domain;
using Identity.Api.Services;
using Markovations.Proveedores.BuildingBlocks.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Endpoints;

public sealed record LoginRequest(string Email, string Password);
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAtUtc, UserDto User);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record ChangeLanguageRequest(string Language);

public sealed record UserDto(
    Guid Id, string Email, string FullName, string Role, Guid? ProviderId,
    string PreferredLanguage, bool MustChangePassword, bool IsActive, DateTimeOffset? LastLoginUtc)
{
    public static UserDto From(User u) => new(
        u.Id, u.Email, u.FullName, u.Role, u.ProviderId, u.PreferredLanguage,
        u.MustChangePassword, u.IsActive, u.LastLoginUtc);
}

public static class AuthEndpoints
{
    public const string LoginRateLimitPolicy = "login";
    private static readonly string[] SupportedLanguages = ["es", "en"];

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identity").WithTags("Auth");

        group.MapPost("/auth/login", LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting(LoginRateLimitPolicy);

        var me = group.MapGroup("/me").RequireAuthorization(Policies.PortalUser);
        me.MapGet("/", GetMeAsync);
        me.MapPost("/password", ChangePasswordAsync);
        me.MapPut("/language", ChangeLanguageAsync);

        return app;
    }

    internal static IResult CodedProblem(int status, string code, string title) =>
        Results.Problem(statusCode: status, title: title, extensions: new Dictionary<string, object?> { ["code"] = code });

    private static async Task<IResult> LoginAsync(
        LoginRequest request, IdentityDb db, IPasswordHasher<User> hasher, TokenService tokens, TimeProvider clock)
    {
        var invalid = CodedProblem(StatusCodes.Status401Unauthorized, "auth.invalidCredentials", "Invalid email or password.");
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            return invalid;
        }

        var now = clock.GetUtcNow();
        var user = await db.Users.SingleOrDefaultAsync(u => u.NormalizedEmail == User.Normalize(request.Email));
        if (user is null || !user.IsActive)
        {
            return invalid;
        }

        if (user.IsLockedOut(now))
        {
            return CodedProblem(StatusCodes.Status423Locked, "auth.lockedOut", "Too many failed attempts. Try again later.");
        }

        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            user.RegisterFailedLogin(now);
            await db.SaveChangesAsync();
            return invalid;
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.HashPassword(user, request.Password);
        }

        user.RegisterSuccessfulLogin(now);
        await db.SaveChangesAsync();

        var token = tokens.CreateToken(user);
        return Results.Ok(new LoginResponse(token.Token, token.ExpiresAtUtc, UserDto.From(user)));
    }

    private static async Task<IResult> GetMeAsync(HttpContext http, IdentityDb db)
    {
        var user = await db.Users.FindAsync(http.User.GetUserId());
        return user is null || !user.IsActive ? Results.Unauthorized() : Results.Ok(UserDto.From(user));
    }

    private static async Task<IResult> ChangePasswordAsync(
        ChangePasswordRequest request, HttpContext http, IdentityDb db, IPasswordHasher<User> hasher, TokenService tokens)
    {
        var user = await db.Users.FindAsync(http.User.GetUserId());
        if (user is null || !user.IsActive)
        {
            return Results.Unauthorized();
        }

        if (hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            return CodedProblem(StatusCodes.Status400BadRequest, "password.currentInvalid", "Current password is incorrect.");
        }

        var errors = PasswordPolicy.Validate(request.NewPassword);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["newPassword"] = [.. errors] });
        }

        if (request.NewPassword == request.CurrentPassword)
        {
            return CodedProblem(StatusCodes.Status400BadRequest, "password.sameAsCurrent", "The new password must be different.");
        }

        user.PasswordHash = hasher.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;
        await db.SaveChangesAsync();

        // New token so the must_change_password claim is cleared right away.
        var token = tokens.CreateToken(user);
        return Results.Ok(new LoginResponse(token.Token, token.ExpiresAtUtc, UserDto.From(user)));
    }

    private static async Task<IResult> ChangeLanguageAsync(ChangeLanguageRequest request, HttpContext http, IdentityDb db)
    {
        if (!SupportedLanguages.Contains(request.Language))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["language"] = ["language.unsupported"] });
        }

        var user = await db.Users.FindAsync(http.User.GetUserId());
        if (user is null)
        {
            return Results.Unauthorized();
        }

        user.PreferredLanguage = request.Language;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
