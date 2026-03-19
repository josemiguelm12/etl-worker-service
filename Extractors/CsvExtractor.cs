using ETLWorkerService.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ETLWorkerService.Extractors;

/// <summary>
/// Extracts data from CSV files.
/// </summary>
public class CsvExtractor : IExtractor
{
    private readonly ILogger<CsvExtractor> _logger;
    private readonly string _csvFilePath;

    public string Name => "CSV Extractor";

    public CsvExtractor(ILogger<CsvExtractor> logger, IConfiguration configuration)
    {
        _logger = logger;
        _csvFilePath = configuration["Extraction:CsvFilePath"] ?? "data.csv";
    }

    public async Task<IEnumerable<ExtractedData>> ExtractAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<ExtractedData>();

        _logger.LogInformation("Starting CSV extraction from: {FilePath}", _csvFilePath);

        try
        {
            if (!File.Exists(_csvFilePath))
            {
                _logger.LogWarning("CSV file not found at {FilePath}. Using simulated data.", _csvFilePath);
                return GetSimulatedData();
            }

            var lines = await File.ReadAllLinesAsync(_csvFilePath, cancellationToken);

            if (lines.Length == 0)
            {
                _logger.LogWarning("CSV file is empty.");
                return results;
            }

            var headers = lines[0].Split(',').Select(h => h.Trim()).ToArray();

            for (int i = 1; i < lines.Length; i++)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                var values = lines[i].Split(',');
                var data = new ExtractedData
                {
                    Source = "CSV",
                    ExtractedAt = DateTime.UtcNow,
                    Data = new Dictionary<string, object?>()
                };

                for (int j = 0; j < headers.Length && j < values.Length; j++)
                {
                    data.Data[headers[j]] = values[j].Trim();
                }

                results.Add(data);
            }

            _logger.LogInformation("CSV extraction completed. {Count} records extracted.", results.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting data from CSV file: {FilePath}", _csvFilePath);
            throw;
        }

        return results;
    }

    private static List<ExtractedData> GetSimulatedData()
    {
        return new List<ExtractedData>
        {
            new()
            {
                Source = "CSV (Simulated)",
                ExtractedAt = DateTime.UtcNow,
                Data = new Dictionary<string, object?>
                {
                    ["Id"] = "1",
                    ["Name"] = "Product A",
                    ["Price"] = "19.99"
                }
            },
            new()
            {
                Source = "CSV (Simulated)",
                ExtractedAt = DateTime.UtcNow,
                Data = new Dictionary<string, object?>
                {
                    ["Id"] = "2",
                    ["Name"] = "Product B",
                    ["Price"] = "29.99"
                }
            },
            new()
            {
                Source = "CSV (Simulated)",
                ExtractedAt = DateTime.UtcNow,
                Data = new Dictionary<string, object?>
                {
                    ["Id"] = "3",
                    ["Name"] = "Product C",
                    ["Price"] = "39.99"
                }
            }
        };
    }
}
