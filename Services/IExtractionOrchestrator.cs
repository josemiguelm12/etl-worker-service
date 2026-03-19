namespace ETLWorkerService.Services;

/// <summary>
/// Interface for orchestrating the extraction process.
/// </summary>
public interface IExtractionOrchestrator
{
    /// <summary>
    /// Runs all extractors sequentially and stores the results.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Total number of records extracted.</returns>
    Task<int> RunExtractionAsync(CancellationToken cancellationToken = default);
}
