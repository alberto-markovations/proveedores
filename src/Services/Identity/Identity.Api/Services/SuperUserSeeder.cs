using Identity.Api.Data;
using Identity.Api.Domain;
using Markovations.Proveedores.BuildingBlocks.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Services;

/// <summary>
/// Creates the first Markovations super user from configuration (Seed:SuperUser:*) when none exists.
/// Set the password through user secrets / Key Vault, never in a committed file.
/// </summary>
public static class SuperUserSeeder
{
    public static async Task SeedAsync(WebApplication app)
    {
        var section = app.Configuration.GetSection("Seed:SuperUser");
        var email = section["Email"];
        var password = section["Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDb>();
        if (await db.Users.AnyAsync(u => u.Role == Roles.SuperUser))
        {
            return;
        }

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var user = new User
        {
            Email = email.Trim(),
            NormalizedEmail = User.Normalize(email),
            FullName = section["FullName"] ?? "Markovations Admin",
            Role = Roles.SuperUser,
            PreferredLanguage = section["Language"] ?? "es",
            MustChangePassword = true,
        };
        user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        app.Logger.LogInformation("Seeded super user {Email}", user.Email);
    }
}
