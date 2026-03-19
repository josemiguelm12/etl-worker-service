using System.Text.Json;
using ETLWorkerService.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ETLWorkerService.Extractors;

/// <summary>
/// Extracts data from a REST API using HttpClient.
/// </summary>
public class ApiExtractor : IExtractor
{
    private readonly ILogger<ApiExtractor> _logger;
    private readonly HttpClient _httpClient;
    private readonly string _apiUrl;

    public string Name => "API Extractor";

    public ApiExtractor(ILogger<ApiExtractor> logger, IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient("ApiExtractor");
        _apiUrl = configuration["Extraction:ApiUrl"] ?? "https://jsonplaceholder.typicode.com/posts";
    }

    public async Task<IEnumerable<ExtractedData>> ExtractAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<ExtractedData>();

        _logger.LogInformation("Starting API extraction from: {ApiUrl}", _apiUrl);

        try
        {
            var response = await _httpClient.GetAsync(_apiUrl, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("API returned status code {StatusCode}. Using simulated data.", response.StatusCode);
                return GetSimulatedData();
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            var jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var jsonDocument = JsonDocument.Parse(content);

            if (jsonDocument.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var element in jsonDocument.RootElement.EnumerateArray())
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    var data = new ExtractedData
                    {
                        Source = "API",
                        ExtractedAt = DateTime.UtcNow,
                        Data = ParseJsonElement(element)
                    };

                    results.Add(data);
                }
            }
            else if (jsonDocument.RootElement.ValueKind == JsonValueKind.Object)
            {
                var data = new ExtractedData
                {
                    Source = "API",
                    ExtractedAt = DateTime.UtcNow,
                    Data = ParseJsonElement(jsonDocument.RootElement)
                };

                results.Add(data);
            }

            _logger.LogInformation("API extraction completed. {Count} records extracted.", results.Count);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error during API extraction from {ApiUrl}.", _apiUrl);
            _logger.LogWarning("Falling back to simulated data.");
            return GetSimulatedData();
        }
        catch (TaskCanceledException ex) when (ex.CancellationToken == cancellationToken)
        {
            _logger.LogWarning("API extraction was cancelled.");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting data from API: {ApiUrl}", _apiUrl);
            throw;
        }

        return results;
    }

    private static Dictionary<string, object?> ParseJsonElement(JsonElement element)
    {
        var result = new Dictionary<string, object?>();

        foreach (var property in element.EnumerateObject())
        {
            result[property.Name] = property.Value.ValueKind switch
            {
                JsonValueKind.String => property.Value.GetString(),
                JsonValueKind.Number => property.Value.TryGetInt64(out var longVal) ? longVal : property.Value.GetDouble(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null => null,
                _ => property.Value.GetRawText()
            };
        }

        return result;
    }

    private static List<ExtractedData> GetSimulatedData()
    {
        return new List<ExtractedData>
        {
            new()
            {
                Source = "API (Simulated)",
                ExtractedAt = DateTime.UtcNow,
                Data = new Dictionary<string, object?>
                {
                    ["id"] = 1,
                    ["userId"] = 1,
                    ["title"] = "Sample Post 1",
                    ["body"] = "This is the body of sample post 1"
                }
            },
            new()
            {
                Source = "API (Simulated)",
                ExtractedAt = DateTime.UtcNow,
                Data = new Dictionary<string, object?>
                {
                    ["id"] = 2,
                    ["userId"] = 1,
                    ["title"] = "Sample Post 2",
                    ["body"] = "This is the body of sample post 2"
                }
            },
            new()
            {
                Source = "API (Simulated)",
                ExtractedAt = DateTime.UtcNow,
                Data = new Dictionary<string, object?>
                {
                    ["id"] = 3,
                    ["userId"] = 2,
                    ["title"] = "Sample Post 3",
                    ["body"] = "This is the body of sample post 3"
                }
            }
        };
    }
}
