WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Ensure the SQLite database file exists before Umbraco opens it.
// On macOS, Microsoft.Data.Sqlite with Cache=Shared uses SQLite's URI VFS internally,
// which cannot CREATE a new file — it can only open an existing one.
// Pre-creating with a plain connection (no Cache=Shared) works around this.
if (builder.Environment.IsDevelopment())
{
    var contentRoot = Path.GetFullPath(builder.Environment.ContentRootPath);
    var dataDir = Path.Combine(contentRoot, "umbraco", "Data");
    Directory.CreateDirectory(dataDir);
    var dbPath = Path.Combine(dataDir, "Umbraco.sqlite.db");

    if (!File.Exists(dbPath))
    {
        using var seed = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}");
        seed.Open();
    }

    // Override the connection string with an absolute path so it works regardless
    // of the process working directory.
    var connectionString = $"Data Source={dbPath};Cache=Shared;Foreign Keys=True;Pooling=True";
    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["ConnectionStrings:umbracoDbDSN"] = connectionString
    });
}

// Azure Blob Storage for media — only add when configured (env or appsettings):
//   Umbraco__Storage__AzureBlob__Media__ConnectionString
//   Umbraco__Storage__AzureBlob__Media__ContainerName
var umbracoBuilder = builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddComposers();

// Use Azure Blob for media only when explicitly configured (e.g. production).
// In Development we use local wwwroot/media to avoid requiring Azure credentials.
var azureConn = builder.Configuration["Umbraco:Storage:AzureBlob:Media:ConnectionString"];
var azureContainer = builder.Configuration["Umbraco:Storage:AzureBlob:Media:ContainerName"];
var useAzureBlob = !builder.Environment.IsDevelopment()
    && !string.IsNullOrWhiteSpace(azureConn)
    && !string.IsNullOrWhiteSpace(azureContainer)
    && !string.Equals(azureConn, "UseDevelopmentStorage=true", StringComparison.OrdinalIgnoreCase);
if (useAzureBlob)
    umbracoBuilder.AddAzureBlobMediaFileSystem();

umbracoBuilder.Build();

WebApplication app = builder.Build();

await app.BootUmbracoAsync();

app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        u.UseWebsite();
    })
    .WithEndpoints(u =>
    {
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

await app.RunAsync();
