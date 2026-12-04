using Azure.Storage.Blobs;
using Documents.Api.Data;
using Documents.Api.Endpoints;
using Documents.Api.Storage;
using Markovations.Proveedores.BuildingBlocks.Data;
using Markovations.Proveedores.BuildingBlocks.Hosting;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.AddPortalServiceDefaults();
builder.Services.AddServiceDbContext<DocumentsDb>(builder.Configuration, DocumentsDb.Schema);
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.Configure<BlobStorageOptions>(builder.Configuration.GetSection(BlobStorageOptions.SectionName));
builder.Services.AddSingleton(sp =>
{
    var options = sp.GetRequiredService<IOptions<BlobStorageOptions>>().Value;
    if (string.IsNullOrWhiteSpace(options.ConnectionString))
    {
        throw new InvalidOperationException("BlobStorage:ConnectionString is not configured.");
    }
    return new BlobContainerClient(options.ConnectionString, options.ContainerName);
});
builder.Services.AddSingleton<IDocumentStorage, AzureBlobDocumentStorage>();

var app = builder.Build();

app.UsePortalServiceDefaults();
app.MapDocumentEndpoints();

await app.MigrateDatabaseAsync<DocumentsDb>();
await AzureBlobDocumentStorage.EnsureContainerAsync(app.Services);

app.Run();
