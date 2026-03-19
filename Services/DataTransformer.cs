using System.Globalization;
using ETLWorkerService.Models;
using Microsoft.Extensions.Logging;

namespace ETLWorkerService.Services;

/// <summary>
/// Transforms and cleans extracted data before storage.
/// </summary>
public class DataTransformer : IDataTransformer
{
    private readonly ILogger<DataTransformer> _logger;

    public DataTransformer(ILogger<DataTransformer> logger)
    {
        _logger = logger;
    }

    public List<ExtractedData> Transform(List<ExtractedData> data)
    {
        if (data == null || data.Count == 0)
        {
            _logger.LogInformation("No data to transform.");
            return new List<ExtractedData>();
        }

        _logger.LogInformation("Starting data transformation for {Count} records.", data.Count);

        var transformedData = data
            .Where(record => record != null)
            .Select(CleanRecord)
            .Where(record => record.Data.Count > 0)
            .ToList();

        // Remove duplicates
        transformedData = RemoveDuplicates(transformedData);

        _logger.LogInformation(
            "Data transformation completed. Input: {Input}, Output: {Output}, Removed: {Removed}",
            data.Count,
            transformedData.Count,
            data.Count - transformedData.Count);

        return transformedData;
    }

    private ExtractedData CleanRecord(ExtractedData record)
    {
        var cleanedData = new Dictionary<string, object?>();

        foreach (var kvp in record.Data)
        {
            var cleanedValue = CleanValue(kvp.Key, kvp.Value);

            // Skip null or empty values
            if (cleanedValue == null)
                continue;

            if (cleanedValue is string str && string.IsNullOrWhiteSpace(str))
                continue;

            cleanedData[kvp.Key] = cleanedValue;
        }

        return new ExtractedData
        {
            Source = record.Source?.Trim() ?? "Unknown",
            ExtractedAt = record.ExtractedAt,
            Data = cleanedData
        };
    }

    private object? CleanValue(string key, object? value)
    {
        if (value == null)
            return null;

        // Handle string values
        if (value is string strValue)
        {
            return NormalizeText(key, strValue);
        }

        // Handle numeric values
        if (IsNumericType(value))
        {
            return ValidateNumericValue(key, value);
        }

        // Handle other types
        return value;
    }

    private string? NormalizeText(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        // Trim whitespace
        var normalized = value.Trim();

        // Normalize to lowercase for specific fields
        if (ShouldLowercase(key))
        {
            normalized = normalized.ToLowerInvariant();
        }

        // Normalize email addresses
        if (IsEmailField(key))
        {
            normalized = NormalizeEmail(normalized);
        }

        // Title case for name fields
        if (IsNameField(key))
        {
            normalized = ToTitleCase(normalized);
        }

        return normalized;
    }

    private static bool ShouldLowercase(string key)
    {
        var lowercaseFields = new[] { "email", "correo", "category", "categoria", "type", "tipo" };
        return lowercaseFields.Any(f => key.Equals(f, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsEmailField(string key)
    {
        return key.Equals("email", StringComparison.OrdinalIgnoreCase) ||
               key.Equals("correo", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsNameField(string key)
    {
        var nameFields = new[] { "name", "nombre", "customername", "productname" };
        return nameFields.Any(f => key.Equals(f, StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeEmail(string email)
    {
        // Lowercase and trim email
        var normalized = email.ToLowerInvariant().Trim();

        // Basic email validation
        if (!normalized.Contains('@') || !normalized.Contains('.'))
        {
            return normalized; // Return as-is if not a valid email format
        }

        return normalized;
    }

    private static string ToTitleCase(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        var textInfo = CultureInfo.InvariantCulture.TextInfo;
        return textInfo.ToTitleCase(text.ToLowerInvariant());
    }

    private static bool IsNumericType(object value)
    {
        return value is int or long or float or double or decimal or
               short or byte or uint or ulong or ushort or sbyte;
    }

    private object? ValidateNumericValue(string key, object value)
    {
        try
        {
            var numericValue = Convert.ToDecimal(value);

            // Validate price/total fields should be non-negative
            if (IsPriceField(key) && numericValue < 0)
            {
                return Math.Abs(numericValue);
            }

            // Validate quantity fields should be positive integers
            if (IsQuantityField(key))
            {
                var intValue = (int)Math.Max(1, Math.Round(numericValue));
                return intValue;
            }

            return value;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsPriceField(string key)
    {
        var priceFields = new[] { "price", "precio", "total", "ordertotal", "amount", "cost", "costo" };
        return priceFields.Any(f => key.Equals(f, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsQuantityField(string key)
    {
        var quantityFields = new[] { "quantity", "cantidad", "count", "qty" };
        return quantityFields.Any(f => key.Equals(f, StringComparison.OrdinalIgnoreCase));
    }

    private List<ExtractedData> RemoveDuplicates(List<ExtractedData> data)
    {
        var seen = new HashSet<string>();
        var uniqueRecords = new List<ExtractedData>();

        foreach (var record in data)
        {
            var hash = GenerateRecordHash(record);

            if (seen.Add(hash))
            {
                uniqueRecords.Add(record);
            }
            else
            {
                _logger.LogDebug("Duplicate record removed from source: {Source}", record.Source);
            }
        }

        if (data.Count != uniqueRecords.Count)
        {
            _logger.LogInformation("Removed {Count} duplicate records.", data.Count - uniqueRecords.Count);
        }

        return uniqueRecords;
    }

    private static string GenerateRecordHash(ExtractedData record)
    {
        var keyValues = record.Data
            .OrderBy(kvp => kvp.Key)
            .Select(kvp => $"{kvp.Key}:{kvp.Value}");

        return $"{record.Source}|{string.Join("|", keyValues)}";
    }
}
