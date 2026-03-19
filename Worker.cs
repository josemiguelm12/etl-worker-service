using ETLWorkerService.Services;

namespace ETLWorkerService;

/// <summary>
/// Background service that orchestrates the ETL extraction process.
/// </summary>
public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IExtractionOrchestrator _orchestrator;
    private readonly IConfiguration _configuration;
    private readonly IDataStore _dataStore;

    public Worker(
        ILogger<Worker> logger,
        IExtractionOrchestrator orchestrator,
        IConfiguration configuration,
        IDataStore dataStore)
    {
        _logger = logger;
        _orchestrator = orchestrator;
        _configuration = configuration;
        _dataStore = dataStore;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSeconds = _configuration.GetValue("Extraction:IntervalInSeconds", 60);

        _logger.LogInformation("ETL Worker Service started. Extraction interval: {Interval} seconds.", intervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _logger.LogInformation("=== ETL Extraction Cycle Started at {Time} ===", DateTimeOffset.Now);

                var startTime = DateTime.UtcNow;
                var recordsExtracted = await _orchestrator.RunExtractionAsync(stoppingToken);
                var duration = DateTime.UtcNow - startTime;

                _logger.LogInformation(
                    "=== ETL Extraction Cycle Completed === Duration: {Duration:F2}s, Records: {Records}",
                    duration.TotalSeconds,
                    recordsExtracted);

                // Output extracted data summary to console
                OutputDataSummary();

                // Clear data store for next cycle (optional - remove if you want to accumulate data)
                _dataStore.Clear();
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("ETL Worker Service is stopping.");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during ETL extraction cycle.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        _logger.LogInformation("ETL Worker Service stopped.");
    }

    private void OutputDataSummary()
    {
        var allData = _dataStore.GetAll().ToList();

        if (!allData.Any())
        {
            _logger.LogInformation("No data extracted in this cycle.");
            return;
        }

        _logger.LogInformation("--- Extracted Data Summary ---");

        var groupedBySource = allData.GroupBy(d => d.Source);

        foreach (var group in groupedBySource)
        {
            _logger.LogInformation("Source: {Source} - {Count} records", group.Key, group.Count());

            // Output first few records as sample
            foreach (var record in group.Take(3))
            {
                _logger.LogDebug("  {Record}", record);
            }

            if (group.Count() > 3)
            {
                _logger.LogDebug("  ... and {Count} more records", group.Count() - 3);
            }
        }

        _logger.LogInformation("--- End of Summary ---");
    }
}
