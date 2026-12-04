using System.Threading.RateLimiting;
using Identity.Api.Data;
using Identity.Api.Domain;
using Identity.Api.Endpoints;
using Identity.Api.Services;
using Markovations.Proveedores.BuildingBlocks.Data;
using Markovations.Proveedores.BuildingBlocks.Hosting;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.AddPortalServiceDefaults();
builder.Services.AddServiceDbContext<IdentityDb>(builder.Configuration, IdentityDb.Schema);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<TokenService>();

// Login throttling per client IP, on top of the per-account lockout.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthEndpoints.LoginRateLimitPolicy, http =>
        RateLimitPartition.GetFixedWindowLimiter(
            http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

app.UsePortalServiceDefaults();
app.UseRateLimiter();

app.MapAuthEndpoints();
app.MapAdminUserEndpoints();

await app.MigrateDatabaseAsync<IdentityDb>();
await SuperUserSeeder.SeedAsync(app);

app.Run();
