using ETLWorkerService.Models;

namespace ETLWorkerService.Extractors;

/// <summary>
/// Interface for all data extractors in the ETL process.
/// </summary>
public interface IExtractor
{
    /// <summary>
    /// Gets the name of the extractor for logging purposes.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Extracts data from the source asynchronously.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token to stop the operation.</param>
    /// <returns>A collection of extracted data records.</returns>
    Task<IEnumerable<ExtractedData>> ExtractAsync(CancellationToken cancellationToken = default);
}
