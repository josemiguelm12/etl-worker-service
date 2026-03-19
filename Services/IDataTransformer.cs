using ETLWorkerService.Models;

namespace ETLWorkerService.Services;

/// <summary>
/// Interface for data transformation operations in the ETL pipeline.
/// </summary>
public interface IDataTransformer
{
    /// <summary>
    /// Transforms and cleans the extracted data.
    /// </summary>
    /// <param name="data">Raw extracted data.</param>
    /// <returns>Cleaned and transformed data.</returns>
    List<ExtractedData> Transform(List<ExtractedData> data);
}
