using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Markovations.Proveedores.BuildingBlocks.Data;

public static class DatabaseExtensions
{
    public const string ConnectionStringName = "PortalDb";

    /// <summary>
    /// All services share one SQL Server database (v1 decision) but each owns its own schema,
    /// including its own migrations history table, so services can later move to separate databases
    /// without code changes.
    /// </summary>
    public static IServiceCollection AddServiceDbContext<TContext>(
        this IServiceCollection services, IConfiguration configuration, string schema)
        where TContext : DbContext
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        services.AddDbContext<TContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsHistoryTable("__EFMigrationsHistory", schema);
                sql.EnableRetryOnFailure(maxRetryCount: 5);
            }));

        return services;
    }

    /// <summary>Applies pending migrations when Database:MigrateOnStartup is true (local dev and first deploys).</summary>
    public static async Task MigrateDatabaseAsync<TContext>(this WebApplication app) where TContext : DbContext
    {
        if (!app.Configuration.GetValue("Database:MigrateOnStartup", false))
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Database");
        logger.LogInformation("Applying migrations for {Context}", typeof(TContext).Name);
        await db.Database.MigrateAsync();
    }
}
