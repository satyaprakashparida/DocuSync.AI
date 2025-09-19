using DocuSync.AI.Application.Interfaces;
using DocuSync.AI.Common.Exceptions;
using Microsoft.Extensions.Logging;

namespace DocuSync.AI.Infrastructure.Repositories;

/// <summary>
/// File system service implementation with security validations
/// </summary>
public class FileSystemService : IFileSystemService
{
    private readonly ILogger<FileSystemService> _logger;
    private readonly HashSet<string> _allowedDirectories;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSystemService"/> class
    /// </summary>
    /// <param name="logger">Logger instance</param>
    public FileSystemService(ILogger<FileSystemService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        // Define allowed directories for security
        _allowedDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SourceServices",
            "DocuSyncAIDemo\\input"
        };
    }

    /// <summary>
    /// Checks if a file exists at the specified path
    /// </summary>
    /// <param name="filePath">Path to the file</param>
    /// <returns>True if file exists, false otherwise</returns>
    public bool FileExists(string filePath)
    {
        try
        {
            if (!ValidateFilePath(filePath))
            {
                _logger.LogWarning("Invalid file path attempted: {FilePath}", filePath);
                return false;
            }

            return File.Exists(filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking file existence for path: {FilePath}", filePath);
            return false;
        }
    }

    /// <summary>
    /// Reads all text from a file asynchronously
    /// </summary>
    /// <param name="filePath">Path to the file</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>File content as string</returns>
    public async Task<string> ReadAllTextAsync(string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!ValidateFilePath(filePath))
            {
                throw new SecurityException($"Access to file path '{filePath}' is not allowed");
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"File not found: {filePath}");
            }

            _logger.LogDebug("Reading file: {FilePath}", filePath);
            return await File.ReadAllTextAsync(filePath, cancellationToken);
        }
        catch (Exception ex) when (!(ex is SecurityException || ex is FileNotFoundException))
        {
            _logger.LogError(ex, "Error reading file: {FilePath}", filePath);
            throw new FileOperationException($"Failed to read file: {filePath}", ex);
        }
    }

    /// <summary>
    /// Gets the absolute path for a relative path
    /// </summary>
    /// <param name="relativePath">Relative path</param>
    /// <returns>Absolute path</returns>
    public string GetAbsolutePath(string relativePath)
    {
        try
        {
            var currentDirectory = Directory.GetCurrentDirectory();
            return Path.Combine(currentDirectory, relativePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting absolute path for: {RelativePath}", relativePath);
            throw new FileOperationException($"Failed to get absolute path for: {relativePath}", ex);
        }
    }

    /// <summary>
    /// Validates that a file path is safe and within allowed directories
    /// </summary>
    /// <param name="filePath">Path to validate</param>
    /// <returns>True if path is safe, false otherwise</returns>
    public bool ValidateFilePath(string filePath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return false;

            // Check for path traversal attempts
            if (filePath.Contains("..") || filePath.Contains("~"))
                return false;

            // Get the directory part of the path
            var directory = Path.GetDirectoryName(filePath);
            if (string.IsNullOrEmpty(directory))
                return false;

            // Check if the directory is in the allowed list
            return _allowedDirectories.Any(allowedDir => 
                directory.Contains(allowedDir, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating file path: {FilePath}", filePath);
            return false;
        }
    }
}