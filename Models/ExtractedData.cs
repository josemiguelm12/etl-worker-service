namespace ETLWorkerService.Models;

/// <summary>
/// Represents a generic extracted data record from any source.
/// </summary>
public class ExtractedData
{
    public string Source { get; set; } = string.Empty;
    public DateTime ExtractedAt { get; set; } = DateTime.UtcNow;
    public Dictionary<string, object?> Data { get; set; } = new();

    public override string ToString()
    {
        var dataString = string.Join(", ", Data.Select(kvp => $"{kvp.Key}: {kvp.Value}"));
        return $"[{Source}] {dataString}";
    }
}
