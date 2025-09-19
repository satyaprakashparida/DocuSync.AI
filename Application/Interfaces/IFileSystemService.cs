namespace DocuSync.AI.Application.Interfaces;

/// <summary>
/// Interface for file system operations
/// </summary>
public interface IFileSystemService
{
    /// <summary>
    /// Checks if a file exists at the specified path
    /// </summary>
    /// <param name="filePath">Path to the file</param>
    /// <returns>True if file exists, false otherwise</returns>
    bool FileExists(string filePath);

    /// <summary>
    /// Reads all text from a file asynchronously
    /// </summary>
    /// <param name="filePath">Path to the file</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>File content as string</returns>
    Task<string> ReadAllTextAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the absolute path for a relative path
    /// </summary>
    /// <param name="relativePath">Relative path</param>
    /// <returns>Absolute path</returns>
    string GetAbsolutePath(string relativePath);

    /// <summary>
    /// Validates that a file path is safe and within allowed directories
    /// </summary>
    /// <param name="filePath">Path to validate</param>
    /// <returns>True if path is safe, false otherwise</returns>
    bool ValidateFilePath(string filePath);
}