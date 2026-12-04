using Markovations.Proveedores.BuildingBlocks.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Markovations.Proveedores.BuildingBlocks.Hosting;

public static class ServiceDefaults
{
    /// <summary>Common setup for every portal microservice: auth, problem details, health checks, OpenAPI.</summary>
    public static WebApplicationBuilder AddPortalServiceDefaults(this WebApplicationBuilder builder)
    {
        builder.Services.AddPortalAuthentication(builder.Configuration);
        builder.Services.AddProblemDetails();
        builder.Services.AddHealthChecks();
        builder.Services.AddOpenApi();

        // Services are only reachable through the gateway (internal network), so trust its X-Forwarded-* headers.
        builder.Services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.KnownIPNetworks.Clear();
            o.KnownProxies.Clear();
        });
        builder.Services.ConfigureHttpJsonOptions(o =>
            o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
        return builder;
    }

    public static WebApplication UsePortalServiceDefaults(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseAuthentication();
        app.UseAuthorization();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.MapHealthChecks("/health").AllowAnonymous();
        return app;
    }

    /// <summary>Returns a 400 ValidationProblem when errors exist, otherwise null.</summary>
    public static IResult? ToValidationProblem(this Dictionary<string, string[]> errors) =>
        errors.Count == 0 ? null : Results.ValidationProblem(errors);
}
