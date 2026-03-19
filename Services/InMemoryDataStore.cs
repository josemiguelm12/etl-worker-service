using System.Collections.Concurrent;
using ETLWorkerService.Models;
using Microsoft.Extensions.Logging;

namespace ETLWorkerService.Services;

/// <summary>
/// In-memory implementation of the data store.
/// </summary>
public class InMemoryDataStore : IDataStore
{
    private readonly ILogger<InMemoryDataStore> _logger;
    private readonly ConcurrentBag<ExtractedData> _data = new();

    public int Count => _data.Count;

    public InMemoryDataStore(ILogger<InMemoryDataStore> logger)
    {
        _logger = logger;
    }

    public Task StoreAsync(IEnumerable<ExtractedData> data, CancellationToken cancellationToken = default)
    {
        var count = 0;
        foreach (var item in data)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            _data.Add(item);
            count++;
        }

        _logger.LogInformation("Stored {Count} records in memory. Total records: {Total}", count, _data.Count);
        return Task.CompletedTask;
    }

    public IEnumerable<ExtractedData> GetAll()
    {
        return _data.ToArray();
    }

    public void Clear()
    {
        _data.Clear();
        _logger.LogInformation("Data store cleared.");
    }
}
