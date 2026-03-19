using ETLWorkerService.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ETLWorkerService.Extractors;

public class DatabaseExtractor : IExtractor
{
    private readonly ILogger<DatabaseExtractor> _logger;
    private readonly string? _connectionString;

    public string Name => "Database Extractor";

    public DatabaseExtractor(ILogger<DatabaseExtractor> logger, IConfiguration configuration)
    {
        _logger = logger;
        _connectionString = configuration.GetConnectionString("DefaultConnection");
    }

    public async Task<IEnumerable<ExtractedData>> ExtractAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<ExtractedData>();

        _logger.LogInformation("Starting database extraction.");

        if (string.IsNullOrEmpty(_connectionString))
        {
            _logger.LogWarning("Connection string not found. Using simulated data.");
            return GetSimulatedData();
        }

        try
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            _logger.LogInformation("Connected to SQL Server.");

            var queries = new[]
            {
                ("Clientes", "SELECT * FROM Clientes"),
                ("Productos", "SELECT * FROM Productos"),
                ("Ventas", "SELECT * FROM Ventas")
            };

            foreach (var (sourceName, query) in queries)
            {
                _logger.LogInformation("Extracting data from {Table}", sourceName);

                await using var command = new SqlCommand(query, connection);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);

                while (await reader.ReadAsync(cancellationToken))
                {
                    var data = new ExtractedData
                    {
                        Source = sourceName,
                        ExtractedAt = DateTime.UtcNow,
                        Data = new Dictionary<string, object?>()
                    };

                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        var columnName = reader.GetName(i);
                        var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                        data.Data[columnName] = value;
                    }

                    results.Add(data);
                }

                await reader.CloseAsync();
            }

            _logger.LogInformation("Database extraction completed. {Count} records extracted.", results.Count);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during extraction.");
            _logger.LogWarning("Falling back to simulated data.");
            return GetSimulatedData();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during extraction.");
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
                Source = "Database (Simulated)",
                ExtractedAt = DateTime.UtcNow,
                Data = new Dictionary<string, object?>
                {
                    ["Id"] = 1,
                    ["CustomerName"] = "John Doe",
                    ["Email"] = "john.doe@example.com",
                    ["OrderTotal"] = 150.00m
                }
            }
        };
    }
}