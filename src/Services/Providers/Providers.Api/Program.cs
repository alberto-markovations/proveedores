using Markovations.Proveedores.BuildingBlocks.Data;
using Markovations.Proveedores.BuildingBlocks.Hosting;
using Providers.Api.Data;
using Providers.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.AddPortalServiceDefaults();
builder.Services.AddServiceDbContext<ProvidersDb>(builder.Configuration, ProvidersDb.Schema);
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

app.UsePortalServiceDefaults();
app.MapProviderEndpoints();

await app.MigrateDatabaseAsync<ProvidersDb>();

app.Run();
