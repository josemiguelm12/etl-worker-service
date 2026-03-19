using System.Data;
using ETLWorkerService.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ETLWorkerService.Services;

/// <summary>
/// SQL Server implementation of the data store using ADO.NET.
/// Stores extracted data into Clientes, Productos, and Ventas tables.
/// </summary>
public class SqlDataStore : IDataStore
{
    private readonly ILogger<SqlDataStore> _logger;
    private readonly string? _connectionString;
    private int _recordCount;

    public int Count => _recordCount;

    public SqlDataStore(ILogger<SqlDataStore> logger, IConfiguration configuration)
    {
        _logger = logger;
        _connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrEmpty(_connectionString))
        {
            _logger.LogWarning("SQL connection string is not configured. Data will not be persisted to database.");
        }
    }

    public async Task StoreAsync(IEnumerable<ExtractedData> data, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(_connectionString))
        {
            _logger.LogWarning("Cannot store data: connection string is not configured.");
            return;
        }

        var dataList = data.ToList();
        if (!dataList.Any())
        {
            _logger.LogInformation("No data to store.");
            return;
        }

        _logger.LogInformation("Starting SQL data store operation for {Count} records.", dataList.Count);

        try
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            _logger.LogDebug("Database connection established.");

            var savedCount = 0;

            foreach (var record in dataList)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning("Store operation was cancelled.");
                    break;
                }

                try
                {
                    var tableName = DetermineTargetTable(record);
                    var rowsSaved = await SaveRecordAsync(connection, record, tableName, cancellationToken);
                    savedCount += rowsSaved;
                }
                catch (SqlException ex)
                {
                    _logger.LogError(ex, "SQL error saving record from source {Source}.", record.Source);
                }
            }

            _recordCount += savedCount;
            _logger.LogInformation("SQL data store completed. {SavedCount} records saved. Total: {TotalCount}", savedCount, _recordCount);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL connection error during data store operation.");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during SQL data store operation.");
            throw;
        }
    }

    public IEnumerable<ExtractedData> GetAll()
    {
        if (string.IsNullOrEmpty(_connectionString))
        {
            _logger.LogWarning("Cannot retrieve data: connection string is not configured.");
            return Enumerable.Empty<ExtractedData>();
        }

        var results = new List<ExtractedData>();

        try
        {
            using var connection = new SqlConnection(_connectionString);
            connection.Open();

            // Retrieve from all tables
            results.AddRange(GetFromClientes(connection));
            results.AddRange(GetFromProductos(connection));
            results.AddRange(GetFromVentas(connection));

            _logger.LogInformation("Retrieved {Count} records from database.", results.Count);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error retrieving data from database.");
        }

        return results;
    }

    public void Clear()
    {
        if (string.IsNullOrEmpty(_connectionString))
        {
            _logger.LogWarning("Cannot clear data: connection string is not configured.");
            return;
        }

        try
        {
            using var connection = new SqlConnection(_connectionString);
            connection.Open();

            using var transaction = connection.BeginTransaction();

            try
            {
                // Clear all ETL tables (order matters for foreign keys)
                ExecuteNonQuery(connection, transaction, "DELETE FROM Ventas");
                ExecuteNonQuery(connection, transaction, "DELETE FROM Productos");
                ExecuteNonQuery(connection, transaction, "DELETE FROM Clientes");

                transaction.Commit();
                _recordCount = 0;

                _logger.LogInformation("All ETL tables cleared successfully.");
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error clearing ETL tables.");
        }
    }

    private static string DetermineTargetTable(ExtractedData record)
    {
        // Determine target table based on data content or source
        var data = record.Data;

        if (data.ContainsKey("CustomerName") || data.ContainsKey("Email") || 
            data.ContainsKey("Cliente") || data.ContainsKey("Nombre"))
        {
            return "Clientes";
        }

        if (data.ContainsKey("Price") || data.ContainsKey("Precio") || 
            data.ContainsKey("Product") || data.ContainsKey("Category"))
        {
            return "Productos";
        }

        if (data.ContainsKey("OrderTotal") || data.ContainsKey("Total") || 
            data.ContainsKey("Venta") || data.ContainsKey("Cantidad"))
        {
            return "Ventas";
        }

        // Default based on source
        return record.Source switch
        {
            "CSV" or "CSV (Simulated)" => "Productos",
            "Database" or "Database (Simulated)" => "Clientes",
            "API" or "API (Simulated)" => "Ventas",
            _ => "Productos"
        };
    }

    private async Task<int> SaveRecordAsync(
        SqlConnection connection, 
        ExtractedData record, 
        string tableName, 
        CancellationToken cancellationToken)
    {
        return tableName switch
        {
            "Clientes" => await SaveToClientesAsync(connection, record, cancellationToken),
            "Productos" => await SaveToProductosAsync(connection, record, cancellationToken),
            "Ventas" => await SaveToVentasAsync(connection, record, cancellationToken),
            _ => 0
        };
    }

    private async Task<int> SaveToClientesAsync(
        SqlConnection connection, 
        ExtractedData record, 
        CancellationToken cancellationToken)
    {
        const string sql = @"
            INSERT INTO Clientes (Nombre, Email, FechaRegistro, Origen)
            VALUES (@Nombre, @Email, @FechaRegistro, @Origen)";

        await using var command = new SqlCommand(sql, connection);

        var nombre = GetValueOrDefault(record.Data, "CustomerName", "Nombre", "Name") ?? "Unknown";
        var email = GetValueOrDefault(record.Data, "Email", "Correo") ?? string.Empty;

        command.Parameters.Add("@Nombre", SqlDbType.NVarChar, 200).Value = nombre;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 200).Value = email;
        command.Parameters.Add("@FechaRegistro", SqlDbType.DateTime2).Value = record.ExtractedAt;
        command.Parameters.Add("@Origen", SqlDbType.NVarChar, 100).Value = record.Source;

        var result = await command.ExecuteNonQueryAsync(cancellationToken);

        _logger.LogDebug("Saved cliente: {Nombre} from {Source}", nombre, record.Source);

        return result;
    }

    private async Task<int> SaveToProductosAsync(
        SqlConnection connection, 
        ExtractedData record, 
        CancellationToken cancellationToken)
    {
        const string sql = @"
            INSERT INTO Productos (Nombre, Precio, Categoria, FechaRegistro, Origen)
            VALUES (@Nombre, @Precio, @Categoria, @FechaRegistro, @Origen)";

        await using var command = new SqlCommand(sql, connection);

        var nombre = GetValueOrDefault(record.Data, "Name", "Nombre", "Product", "title") ?? "Unknown";
        var precioStr = GetValueOrDefault(record.Data, "Price", "Precio") ?? "0";
        var categoria = GetValueOrDefault(record.Data, "Category", "Categoria") ?? "General";

        decimal.TryParse(precioStr?.ToString().Replace("$", ""), out var precio);

        command.Parameters.Add("@Nombre", SqlDbType.NVarChar, 200).Value = nombre;
        command.Parameters.Add("@Precio", SqlDbType.Decimal).Value = precio;
        command.Parameters.Add("@Categoria", SqlDbType.NVarChar, 100).Value = categoria;
        command.Parameters.Add("@FechaRegistro", SqlDbType.DateTime2).Value = record.ExtractedAt;
        command.Parameters.Add("@Origen", SqlDbType.NVarChar, 100).Value = record.Source;

        var result = await command.ExecuteNonQueryAsync(cancellationToken);

        _logger.LogDebug("Saved producto: {Nombre} - ${Precio} from {Source}", nombre, precio, record.Source);

        return result;
    }

    private async Task<int> SaveToVentasAsync(
        SqlConnection connection, 
        ExtractedData record, 
        CancellationToken cancellationToken)
    {
        const string sql = @"
            INSERT INTO Ventas (Descripcion, Total, Cantidad, FechaVenta, Origen)
            VALUES (@Descripcion, @Total, @Cantidad, @FechaVenta, @Origen)";

        await using var command = new SqlCommand(sql, connection);

        var descripcion = GetValueOrDefault(record.Data, "title", "body", "Description", "Descripcion") ?? "N/A";
        var totalStr = GetValueOrDefault(record.Data, "OrderTotal", "Total", "Amount") ?? "0";
        var cantidadStr = GetValueOrDefault(record.Data, "Quantity", "Cantidad", "id") ?? "1";

        decimal.TryParse(totalStr?.ToString().Replace("$", ""), out var total);
        int.TryParse(cantidadStr?.ToString(), out var cantidad);
        cantidad = cantidad == 0 ? 1 : cantidad;

        command.Parameters.Add("@Descripcion", SqlDbType.NVarChar, 500).Value = descripcion;
        command.Parameters.Add("@Total", SqlDbType.Decimal).Value = total;
        command.Parameters.Add("@Cantidad", SqlDbType.Int).Value = cantidad;
        command.Parameters.Add("@FechaVenta", SqlDbType.DateTime2).Value = record.ExtractedAt;
        command.Parameters.Add("@Origen", SqlDbType.NVarChar, 100).Value = record.Source;

        var result = await command.ExecuteNonQueryAsync(cancellationToken);

        _logger.LogDebug("Saved venta: {Descripcion} - ${Total} from {Source}", descripcion, total, record.Source);

        return result;
    }

    private static string? GetValueOrDefault(Dictionary<string, object?> data, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (data.TryGetValue(key, out var value) && value != null)
            {
                return value.ToString();
            }
        }
        return null;
    }

    private IEnumerable<ExtractedData> GetFromClientes(SqlConnection connection)
    {
        const string sql = "SELECT Nombre, Email, FechaRegistro, Origen FROM Clientes";
        
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();

        var results = new List<ExtractedData>();

        while (reader.Read())
        {
            results.Add(new ExtractedData
            {
                Source = reader.GetString(3),
                ExtractedAt = reader.GetDateTime(2),
                Data = new Dictionary<string, object?>
                {
                    ["Nombre"] = reader.GetString(0),
                    ["Email"] = reader.GetString(1)
                }
            });
        }

        return results;
    }

    private IEnumerable<ExtractedData> GetFromProductos(SqlConnection connection)
    {
        const string sql = "SELECT Nombre, Precio, Categoria, FechaRegistro, Origen FROM Productos";
        
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();

        var results = new List<ExtractedData>();

        while (reader.Read())
        {
            results.Add(new ExtractedData
            {
                Source = reader.GetString(4),
                ExtractedAt = reader.GetDateTime(3),
                Data = new Dictionary<string, object?>
                {
                    ["Nombre"] = reader.GetString(0),
                    ["Precio"] = reader.GetDecimal(1),
                    ["Categoria"] = reader.GetString(2)
                }
            });
        }

        return results;
    }

    private IEnumerable<ExtractedData> GetFromVentas(SqlConnection connection)
    {
        const string sql = "SELECT Descripcion, Total, Cantidad, FechaVenta, Origen FROM Ventas";
        
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();

        var results = new List<ExtractedData>();

        while (reader.Read())
        {
            results.Add(new ExtractedData
            {
                Source = reader.GetString(4),
                ExtractedAt = reader.GetDateTime(3),
                Data = new Dictionary<string, object?>
                {
                    ["Descripcion"] = reader.GetString(0),
                    ["Total"] = reader.GetDecimal(1),
                    ["Cantidad"] = reader.GetInt32(2)
                }
            });
        }

        return results;
    }

    private static void ExecuteNonQuery(SqlConnection connection, SqlTransaction transaction, string sql)
    {
        using var command = new SqlCommand(sql, connection, transaction);
        command.ExecuteNonQuery();
    }
}
