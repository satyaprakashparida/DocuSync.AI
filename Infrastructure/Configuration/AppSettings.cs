using System.ComponentModel.DataAnnotations;

namespace DocuSync.AI.Infrastructure.Configuration;

/// <summary>
/// Configuration settings for the application
/// </summary>
public class ApplicationSettings
{
    /// <summary>
    /// Configuration section name
    /// </summary>
    public const string SectionName = "Application";

    /// <summary>
    /// Gets or sets the application name
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = "DocuSync.AI";

    /// <summary>
    /// Gets or sets the application version
    /// </summary>
    [Required]
    [StringLength(20)]
    public string Version { get; set; } = "1.0.0";

    /// <summary>
    /// Gets or sets the environment name
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Environment { get; set; } = "Development";

    /// <summary>
    /// Gets or sets whether debug mode is enabled
    /// </summary>
    public bool DebugMode { get; set; } = false;
}

/// <summary>
/// Configuration settings for file operations
/// </summary>
public class FileSettings
{
    /// <summary>
    /// Configuration section name
    /// </summary>
    public const string SectionName = "FileSettings";

    /// <summary>
    /// Gets or sets the input directory path
    /// </summary>
    [Required]
    [StringLength(500)]
    public string InputDirectory { get; set; } = "SourceServices";

    /// <summary>
    /// Gets or sets the maximum file size in bytes
    /// </summary>
    [Range(1, int.MaxValue)]
    public int MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024; // 10MB

    /// <summary>
    /// Gets or sets allowed file extensions
    /// </summary>
    public List<string> AllowedExtensions { get; set; } = new() { ".cs" };

    /// <summary>
    /// Gets or sets the file read timeout in milliseconds
    /// </summary>
    [Range(1000, 60000)]
    public int ReadTimeoutMs { get; set; } = 30000;
}

/// <summary>
/// Configuration settings for analysis operations
/// </summary>
public class AnalysisSettings
{
    /// <summary>
    /// Configuration section name
    /// </summary>
    public const string SectionName = "AnalysisSettings";

    /// <summary>
    /// Gets or sets the minimum confidence score for matches
    /// </summary>
    [Range(0, 100)]
    public int MinConfidenceScore { get; set; } = 10;

    /// <summary>
    /// Gets or sets the maximum number of results to return
    /// </summary>
    [Range(1, 1000)]
    public int MaxResults { get; set; } = 100;

    /// <summary>
    /// Gets or sets whether to include method code in results
    /// </summary>
    public bool IncludeMethodCode { get; set; } = true;

    /// <summary>
    /// Gets or sets the analysis timeout in milliseconds
    /// </summary>
    [Range(5000, 300000)]
    public int AnalysisTimeoutMs { get; set; } = 60000;

    /// <summary>
    /// Gets or sets whether to cache analysis results
    /// </summary>
    public bool EnableCaching { get; set; } = true;

    /// <summary>
    /// Gets or sets the cache expiry time in minutes
    /// </summary>
    [Range(1, 1440)]
    public int CacheExpiryMinutes { get; set; } = 60;
}