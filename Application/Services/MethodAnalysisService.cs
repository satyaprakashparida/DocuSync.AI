using DocuSync.AI.Application.Interfaces;
using DocuSync.AI.Domain.Models;
using DocuSync.AI.Common.Constants;
using DocuSync.AI.Common.Exceptions;
using DocuSync.AI.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;

namespace DocuSync.AI.Application.Services;

/// <summary>
/// Service for method analysis operations with caching and validation
/// </summary>
public class MethodAnalysisService : IMethodAnalysisService
{
    private readonly ILogger<MethodAnalysisService> _logger;
    private readonly ISourceCodeAnalyzer _sourceCodeAnalyzer;
    private readonly IFileSystemService _fileSystemService;
    private readonly AnalysisSettings _analysisSettings;
    private readonly FileSettings _fileSettings;
    private readonly Dictionary<string, (KpiSearchResult Result, DateTime Timestamp)> _cache;

    /// <summary>
    /// Initializes a new instance of the <see cref="MethodAnalysisService"/> class
    /// </summary>
    /// <param name="logger">Logger instance</param>
    /// <param name="sourceCodeAnalyzer">Source code analyzer</param>
    /// <param name="fileSystemService">File system service</param>
    /// <param name="analysisOptions">Analysis configuration options</param>
    /// <param name="fileOptions">File configuration options</param>
    public MethodAnalysisService(
        ILogger<MethodAnalysisService> logger,
        ISourceCodeAnalyzer sourceCodeAnalyzer,
        IFileSystemService fileSystemService,
        IOptions<AnalysisSettings> analysisOptions,
        IOptions<FileSettings> fileOptions)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _sourceCodeAnalyzer = sourceCodeAnalyzer ?? throw new ArgumentNullException(nameof(sourceCodeAnalyzer));
        _fileSystemService = fileSystemService ?? throw new ArgumentNullException(nameof(fileSystemService));
        _analysisSettings = analysisOptions?.Value ?? throw new ArgumentNullException(nameof(analysisOptions));
        _fileSettings = fileOptions?.Value ?? throw new ArgumentNullException(nameof(fileOptions));
        _cache = new Dictionary<string, (KpiSearchResult, DateTime)>();
    }

    /// <summary>
    /// Analyzes the source code to find methods related to the specified KPI
    /// </summary>
    /// <param name="kpiName">The KPI name to search for</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>KPI search result containing found methods</returns>
    public async Task<KpiSearchResult> AnalyzeKpiAsync(string kpiName, CancellationToken cancellationToken = default)
    {
        var result = new KpiSearchResult
        {
            KpiName = kpiName,
            SearchTimestamp = DateTime.UtcNow
        };

        try
        {
            _logger.LogInformation("Starting KPI analysis for: {KpiName}", kpiName);

            // Validate input
            if (!ValidateKpiName(kpiName))
            {
                var error = $"Invalid KPI name: {kpiName}. Must be 3-200 characters and contain only letters, numbers, and underscores.";
                result.SearchError = error;
                _logger.LogWarning(error);
                return result;
            }

            // Check cache if enabled
            if (_analysisSettings.EnableCaching && TryGetFromCache(kpiName, out var cachedResult))
            {
                _logger.LogDebug("Returning cached result for KPI: {KpiName}", kpiName);
                return cachedResult;
            }

            // Get all source file paths from SourceServices directory
            var sourceFilePaths = GetAllSourceFilePaths();
            if (!sourceFilePaths.Any())
            {
                var error = "No source files found in SourceServices directory";
                result.SearchError = error;
                _logger.LogError(error);
                return result;
            }

            var allMethods = new List<MethodInfo>();

            // Perform analysis on all source files with timeout
            using var timeoutCts = new CancellationTokenSource(_analysisSettings.AnalysisTimeoutMs);
            using var combinedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            foreach (var filePath in sourceFilePaths)
            {
                try
                {
                    _logger.LogDebug("Analyzing file: {FilePath} for KPI: {KpiName}", filePath, kpiName);
                    var methods = await _sourceCodeAnalyzer.AnalyzeFileAsync(filePath, kpiName, combinedCts.Token);
                    allMethods.AddRange(methods);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to analyze file: {FilePath} for KPI: {KpiName}", filePath, kpiName);
                    // Continue with other files
                }
            }

            result.FoundMethods = allMethods
                .Where(m => m.MatchConfidence >= _analysisSettings.MinConfidenceScore)
                .OrderByDescending(m => m.MatchConfidence)
                .Take(_analysisSettings.MaxResults)
                .ToList();

            // Cache result if enabled
            if (_analysisSettings.EnableCaching)
            {
                CacheResult(kpiName, result);
            }

            _logger.LogInformation("KPI analysis completed for: {KpiName}. Found {MethodCount} methods", 
                kpiName, result.FoundMethods.Count);

            return result;
        }
        catch (OperationCanceledException)
        {
            var error = $"Analysis timeout for KPI: {kpiName}";
            result.SearchError = error;
            _logger.LogWarning(error);
            return result;
        }
        catch (Exception ex)
        {
            var error = $"Analysis failed for KPI: {kpiName}";
            result.SearchError = $"{error}: {ex.Message}";
            _logger.LogError(ex, error);
            return result;
        }
    }

    /// <summary>
    /// Validates the KPI name format and requirements
    /// </summary>
    /// <param name="kpiName">The KPI name to validate</param>
    /// <returns>True if valid, false otherwise</returns>
    public bool ValidateKpiName(string kpiName)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(kpiName))
                return false;

            if (kpiName.Length < ApplicationConstants.Kpi.MinKpiNameLength || 
                kpiName.Length > ApplicationConstants.Kpi.MaxKpiNameLength)
                return false;

            return Regex.IsMatch(kpiName, ApplicationConstants.Kpi.KpiNamePattern);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating KPI name: {KpiName}", kpiName);
            return false;
        }
    }

    /// <summary>
    /// Gets all available KPI names from all source code files
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of available KPI names</returns>
    public async Task<IEnumerable<string>> GetAvailableKpiNamesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Extracting available KPI names from all source files");

            var sourceFilePaths = GetAllSourceFilePaths();
            if (!sourceFilePaths.Any())
            {
                _logger.LogWarning("No source files found in SourceServices directory");
                return Enumerable.Empty<string>();
            }

            var kpiNames = new HashSet<string>();

            foreach (var filePath in sourceFilePaths)
            {
                try
                {
                    var sourceCode = await _fileSystemService.ReadAllTextAsync(filePath, cancellationToken);
                    
                    // Extract from RuleType enum patterns
                    var ruleTypeMatches = Regex.Matches(sourceCode, @"RuleType\.(\w+)", RegexOptions.IgnoreCase);
                    foreach (Match match in ruleTypeMatches)
                    {
                        if (match.Groups.Count > 1)
                        {
                            kpiNames.Add(match.Groups[1].Value);
                        }
                    }

                    // Extract from string literals that look like KPI names
                    var stringMatches = Regex.Matches(sourceCode, @"""([A-Za-z0-9_]{3,})""", RegexOptions.IgnoreCase);
                    foreach (Match match in stringMatches)
                    {
                        if (match.Groups.Count > 1)
                        {
                            var kpiName = match.Groups[1].Value;
                            // Filter for likely KPI names (containing underscores and uppercase letters)
                            if (kpiName.Contains('_') && kpiName.Any(char.IsUpper))
                            {
                                kpiNames.Add(kpiName);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to extract KPI names from file: {FilePath}", filePath);
                    // Continue with other files
                }
            }

            _logger.LogInformation("Found {KpiCount} available KPI names from {FileCount} source files", kpiNames.Count, sourceFilePaths.Count());
            return kpiNames.OrderBy(k => k);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting available KPI names");
            return Enumerable.Empty<string>();
        }
    }

    /// <summary>
    /// Gets all source file paths from the SourceServices directory
    /// </summary>
    /// <returns>List of source file paths</returns>
    private IEnumerable<string> GetAllSourceFilePaths()
    {
        var sourceFiles = new List<string>();

        try
        {
            var sourceDirectory = _fileSystemService.GetAbsolutePath(_fileSettings.InputDirectory);
            
            if (!Directory.Exists(sourceDirectory))
            {
                _logger.LogWarning("SourceServices directory not found: {SourceDirectory}", sourceDirectory);
                return sourceFiles;
            }

            // Get all .cs files from SourceServices directory
            var allCsFiles = Directory.GetFiles(sourceDirectory, ApplicationConstants.FilePaths.ServiceFilePattern, SearchOption.TopDirectoryOnly);
            
            foreach (var filePath in allCsFiles)
            {
                if (_fileSystemService.FileExists(filePath))
                {
                    sourceFiles.Add(filePath);
                    _logger.LogDebug("Found source file: {FilePath}", filePath);
                }
            }

            _logger.LogInformation("Found {FileCount} source files in SourceServices directory", sourceFiles.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting source file paths from SourceServices directory");
        }

        return sourceFiles;
    }

    /// <summary>
    /// Tries to get result from cache
    /// </summary>
    /// <param name="kpiName">KPI name</param>
    /// <param name="result">Cached result</param>
    /// <returns>True if found in cache and not expired</returns>
    private bool TryGetFromCache(string kpiName, out KpiSearchResult result)
    {
        result = null!;

        if (!_cache.TryGetValue(kpiName, out var cached))
            return false;

        var age = DateTime.UtcNow - cached.Timestamp;
        if (age.TotalMinutes > _analysisSettings.CacheExpiryMinutes)
        {
            _cache.Remove(kpiName);
            return false;
        }

        result = cached.Result;
        return true;
    }

    /// <summary>
    /// Caches the analysis result
    /// </summary>
    /// <param name="kpiName">KPI name</param>
    /// <param name="result">Result to cache</param>
    private void CacheResult(string kpiName, KpiSearchResult result)
    {
        try
        {
            // Simple cache cleanup - remove expired entries
            var expiredKeys = _cache
                .Where(kvp => DateTime.UtcNow - kvp.Value.Timestamp > TimeSpan.FromMinutes(_analysisSettings.CacheExpiryMinutes))
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in expiredKeys)
            {
                _cache.Remove(key);
            }

            _cache[kpiName] = (result, DateTime.UtcNow);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error caching result for KPI: {KpiName}", kpiName);
        }
    }
}