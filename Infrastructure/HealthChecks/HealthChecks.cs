using Microsoft.Extensions.Diagnostics.HealthChecks;
using DocuSync.AI.Application.Interfaces;
using DocuSync.AI.Common.Constants;

namespace DocuSync.AI.Infrastructure.HealthChecks;

/// <summary>
/// Health check for file system availability
/// </summary>
public class FileSystemHealthCheck : IHealthCheck
{
    private readonly IFileSystemService _fileSystemService;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSystemHealthCheck"/> class
    /// </summary>
    /// <param name="fileSystemService">File system service</param>
    public FileSystemHealthCheck(IFileSystemService fileSystemService)
    {
        _fileSystemService = fileSystemService ?? throw new ArgumentNullException(nameof(fileSystemService));
    }

    /// <summary>
    /// Performs health check
    /// </summary>
    /// <param name="context">Health check context</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Health check result</returns>
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            var sourceServicesDirectory = ApplicationConstants.FilePaths.SourceServicesDirectory;
            var sourceFiles = Directory.GetFiles(sourceServicesDirectory, ApplicationConstants.FilePaths.ServiceFilePattern)
                .Where(file => ApplicationConstants.FilePaths.ServiceFileNames.Contains(Path.GetFileName(file)))
                .ToList();

            var data = new Dictionary<string, object>
            {
                { "sourceServicesDirectory", sourceServicesDirectory },
                { "totalServiceFiles", sourceFiles.Count },
                { "expectedServiceFiles", ApplicationConstants.FilePaths.ServiceFileNames.Length },
                { "allFilesExist", sourceFiles.All(_fileSystemService.FileExists) }
            };

            if (sourceFiles.Any() && sourceFiles.All(_fileSystemService.FileExists))
            {
                // Try to read a small portion from the first file to test file access
                var firstFile = sourceFiles.First();
                var content = await _fileSystemService.ReadAllTextAsync(firstFile, cancellationToken);
                data["testFilePath"] = firstFile;
                data["testFileSizeBytes"] = content.Length;
                data["canRead"] = true;

                return HealthCheckResult.Healthy("File system is accessible", data);
            }
            else
            {
                return HealthCheckResult.Degraded("Input file not found", null, data);
            }
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("File system check failed", ex);
        }
    }
}

/// <summary>
/// Health check for analysis service functionality
/// </summary>
public class AnalysisServiceHealthCheck : IHealthCheck
{
    private readonly IMethodAnalysisService _methodAnalysisService;

    /// <summary>
    /// Initializes a new instance of the <see cref="AnalysisServiceHealthCheck"/> class
    /// </summary>
    /// <param name="methodAnalysisService">Method analysis service</param>
    public AnalysisServiceHealthCheck(IMethodAnalysisService methodAnalysisService)
    {
        _methodAnalysisService = methodAnalysisService ?? throw new ArgumentNullException(nameof(methodAnalysisService));
    }

    /// <summary>
    /// Performs health check
    /// </summary>
    /// <param name="context">Health check context</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Health check result</returns>
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            using var combinedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            // Test basic functionality with a simple validation
            var isValidKpi = await Task.Run(() => _methodAnalysisService.ValidateKpiName("TEST_KPI"), combinedCts.Token);
            
            var data = new Dictionary<string, object>
            {
                { "validationWorking", isValidKpi },
                { "timestamp", DateTime.UtcNow }
            };

            if (isValidKpi)
            {
                return HealthCheckResult.Healthy("Analysis service is operational", data);
            }
            else
            {
                return HealthCheckResult.Degraded("Analysis service validation failed", null, data);
            }
        }
        catch (OperationCanceledException)
        {
            return HealthCheckResult.Degraded("Analysis service health check timed out");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Analysis service check failed", ex);
        }
    }
}