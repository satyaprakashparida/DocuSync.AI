using DocuSync.AI.Domain.Models;

namespace DocuSync.AI.Application.Interfaces;

/// <summary>
/// Interface for method analysis operations
/// </summary>
public interface IMethodAnalysisService
{
    /// <summary>
    /// Analyzes the source code to find methods related to the specified KPI
    /// </summary>
    /// <param name="kpiName">The KPI name to search for</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>KPI search result containing found methods</returns>
    Task<KpiSearchResult> AnalyzeKpiAsync(string kpiName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates the KPI name format and requirements
    /// </summary>
    /// <param name="kpiName">The KPI name to validate</param>
    /// <returns>True if valid, false otherwise</returns>
    bool ValidateKpiName(string kpiName);

    /// <summary>
    /// Gets all available KPI names from the source code
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of available KPI names</returns>
    Task<IEnumerable<string>> GetAvailableKpiNamesAsync(CancellationToken cancellationToken = default);
}