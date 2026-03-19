using ETLWorkerService.Extractors;
using Microsoft.Extensions.Logging;

namespace ETLWorkerService.Services;

/// <summary>
/// Orchestrates the extraction process by running all extractors sequentially.
/// </summary>
public class ExtractionOrchestrator : IExtractionOrchestrator
{
    private readonly ILogger<ExtractionOrchestrator> _logger;
    private readonly IEnumerable<IExtractor> _extractors;
    private readonly IDataTransformer _transformer;
    private readonly IDataStore _dataStore;

    public ExtractionOrchestrator(
        ILogger<ExtractionOrchestrator> logger,
        IEnumerable<IExtractor> extractors,
        IDataTransformer transformer,
        IDataStore dataStore)
    {
        _logger = logger;
        _extractors = extractors;
        _transformer = transformer;
        _dataStore = dataStore;
    }

    public async Task<int> RunExtractionAsync(CancellationToken cancellationToken = default)
    {
        var totalRecords = 0;

        _logger.LogInformation("Starting extraction process with {Count} extractor(s).", _extractors.Count());

        foreach (var extractor in _extractors)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning("Extraction process was cancelled.");
                break;
            }

            try
            {
                _logger.LogInformation("Running {ExtractorName}...", extractor.Name);
                var startTime = DateTime.UtcNow;

                // Extract
                var data = await extractor.ExtractAsync(cancellationToken);
                var dataList = data.ToList();
                _logger.LogDebug("{ExtractorName} extracted {Count} raw records.", extractor.Name, dataList.Count);

                // Transform
                var transformedData = _transformer.Transform(dataList);
                _logger.LogDebug("{ExtractorName} transformed to {Count} clean records.", extractor.Name, transformedData.Count);

                // Load
                await _dataStore.StoreAsync(transformedData, cancellationToken);

                var duration = DateTime.UtcNow - startTime;
                _logger.LogInformation(
                    "{ExtractorName} completed in {Duration:F2}s. Extracted: {Extracted}, Stored: {Stored}",
                    extractor.Name,
                    duration.TotalSeconds,
                    dataList.Count,
                    transformedData.Count);

                totalRecords += transformedData.Count;
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("{ExtractorName} was cancelled.", extractor.Name);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error running {ExtractorName}. Continuing with next extractor.", extractor.Name);
            }
        }

        _logger.LogInformation(
            "Extraction process completed. Total records extracted: {TotalRecords}. Data store contains: {StoreCount} records.",
            totalRecords,
            _dataStore.Count);

        return totalRecords;
    }
}
