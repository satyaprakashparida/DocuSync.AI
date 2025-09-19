using System.ComponentModel.DataAnnotations;

namespace DocuSync.AI.Domain.Models;

/// <summary>
/// Represents the result of a KPI search operation
/// </summary>
public class KpiSearchResult
{
    /// <summary>
    /// Gets or sets the KPI name that was searched for
    /// </summary>
    [Required]
    [StringLength(200)]
    public string KpiName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the list of methods found for this KPI
    /// </summary>
    public List<MethodInfo> FoundMethods { get; set; } = new();

    /// <summary>
    /// Gets or sets the search timestamp
    /// </summary>
    public DateTime SearchTimestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets any search-related errors
    /// </summary>
    public string? SearchError { get; set; }
}

/// <summary>
/// Represents information about a method found during KPI analysis
/// </summary>
public class MethodInfo
{
    /// <summary>
    /// Gets or sets the method name
    /// </summary>
    [Required]
    [StringLength(300)]
    public string MethodName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the complete method signature
    /// </summary>
    public string? MethodSignature { get; set; }

    /// <summary>
    /// Gets or sets the complete method source code
    /// </summary>
    public string? MethodCode { get; set; }

    /// <summary>
    /// Gets or sets the line number where the method starts
    /// </summary>
    public int StartLine { get; set; }

    /// <summary>
    /// Gets or sets the line number where the method ends
    /// </summary>
    public int EndLine { get; set; }

    /// <summary>
    /// Gets or sets the method documentation/summary
    /// </summary>
    public string? Documentation { get; set; }

    /// <summary>
    /// Gets or sets any comments associated with the method
    /// </summary>
    public List<string> Comments { get; set; } = new();

    /// <summary>
    /// Gets or sets the confidence score of the KPI match (0-100)
    /// </summary>
    [Range(0, 100)]
    public int MatchConfidence { get; set; }
}