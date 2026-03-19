using ETLWorkerService.Models;

namespace ETLWorkerService.Services;

/// <summary>
/// Interface for storing extracted data.
/// </summary>
public interface IDataStore
{
    /// <summary>
    /// Stores the extracted data.
    /// </summary>
    /// <param name="data">Collection of extracted data to store.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task StoreAsync(IEnumerable<ExtractedData> data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all stored data.
    /// </summary>
    /// <returns>Collection of all stored extracted data.</returns>
    IEnumerable<ExtractedData> GetAll();

    /// <summary>
    /// Clears all stored data.
    /// </summary>
    void Clear();

    /// <summary>
    /// Gets the count of stored records.
    /// </summary>
    int Count { get; }
}
