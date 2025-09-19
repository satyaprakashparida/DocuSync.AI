using DocuSync.AI.Application.Interfaces;
using DocuSync.AI.Common.Constants;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Text.Json;

namespace DocuSync.AI.Tools;

/// <summary>
/// IUC MCP tool for analyzing C# source code to find KPI-related methods.
/// This tool uses dependency injection and proper error handling.
/// </summary>
[McpServerToolType]
public class MethodAnalysisTool
{
    private readonly IMethodAnalysisService _methodAnalysisService;
    private readonly ILogger<MethodAnalysisTool> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MethodAnalysisTool"/> class
    /// </summary>
    /// <param name="methodAnalysisService">Method analysis service</param>
    /// <param name="logger">Logger instance</param>
    public MethodAnalysisTool(IMethodAnalysisService methodAnalysisService, ILogger<MethodAnalysisTool> logger)
    {
        _methodAnalysisService = methodAnalysisService ?? throw new ArgumentNullException(nameof(methodAnalysisService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Finds and returns the complete method code for methods related to the specified KPI name.
    /// </summary>
    /// <param name="kpiName">The KPI name to search for in method names, comments, and code</param>
    /// <returns>JSON string containing details of all matching methods</returns>
    [McpServerTool]
    [Description("Analyzes all service files in SourceServices directory and returns complete method code for methods containing the specified KPI name.")]
    public async Task<string> GetMethodDetails(string kpiName)
    {
        var operationId = Guid.NewGuid();
        
        try
        {
            _logger.LogInformation("Starting IUC KPI analysis operation {OperationId} for KPI: {KpiName}", 
                operationId, kpiName);

            if (string.IsNullOrWhiteSpace(kpiName))
            {
                var error = "KPI name cannot be null or empty";
                _logger.LogWarning("IUC KPI analysis failed {OperationId}: {Error}", operationId, error);
                return CreateErrorResponse(error);
            }

            var result = await _methodAnalysisService.AnalyzeKpiAsync(kpiName);

            if (!string.IsNullOrEmpty(result.SearchError))
            {
                _logger.LogWarning("IUC KPI analysis completed with errors {OperationId}: {Error}", 
                    operationId, result.SearchError);
            }
            else
            {
                _logger.LogInformation("IUC KPI analysis completed successfully {OperationId}. Found {MethodCount} methods across all service files", 
                    operationId, result.FoundMethods.Count);
            }

            return JsonSerializer.Serialize(result, new JsonSerializerOptions 
            { 
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "IUC KPI analysis failed {OperationId} for KPI: {KpiName}", operationId, kpiName);
            return CreateErrorResponse($"IUC KPI analysis failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Creates an error response in JSON format
    /// </summary>
    /// <param name="errorMessage">Error message</param>
    /// <returns>JSON error response</returns>
    private static string CreateErrorResponse(string errorMessage)
    {
        var errorResponse = new
        {
            Error = errorMessage,
            Timestamp = DateTime.UtcNow,
            Success = false
        };

        return JsonSerializer.Serialize(errorResponse, new JsonSerializerOptions 
        { 
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
    }
}