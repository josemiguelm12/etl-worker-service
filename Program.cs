using ETLWorkerService;
using ETLWorkerService.Extractors;
using ETLWorkerService.Services;

var builder = Host.CreateApplicationBuilder(args);

// Register HttpClient factory for API extractor
builder.Services.AddHttpClient("ApiExtractor", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.DefaultRequestHeaders.Add("User-Agent", "ETLWorkerService/1.0");
});

// Register extractors (order matters for sequential execution)
builder.Services.AddSingleton<IExtractor, CsvExtractor>();
builder.Services.AddSingleton<IExtractor, DatabaseExtractor>();
builder.Services.AddSingleton<IExtractor, ApiExtractor>();

// Register transformer
builder.Services.AddSingleton<IDataTransformer, DataTransformer>();

// Register data store based on configuration
var useDatabase = builder.Configuration.GetValue("DataStore:UseDatabase", false);
if (useDatabase)
{
    builder.Services.AddSingleton<IDataStore, SqlDataStore>();
}
else
{
    builder.Services.AddSingleton<IDataStore, InMemoryDataStore>();
}

builder.Services.AddSingleton<IExtractionOrchestrator, ExtractionOrchestrator>();

// Register the worker
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
