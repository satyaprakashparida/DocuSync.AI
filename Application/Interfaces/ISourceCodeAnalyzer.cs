namespace DocuSync.AI.Application.Interfaces;

/// <summary>
/// Interface for source code analysis operations
/// </summary>
public interface ISourceCodeAnalyzer
{
    /// <summary>
    /// Analyzes a C# source file for methods containing specific patterns
    /// </summary>
    /// <param name="filePath">Path to the source file</param>
    /// <param name="searchPattern">Pattern to search for</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of method information</returns>
    Task<IEnumerable<Domain.Models.MethodInfo>> AnalyzeFileAsync(string filePath, string searchPattern, CancellationToken cancellationToken = default);

    /// <summary>
    /// Extracts method source code from a syntax tree
    /// </summary>
    /// <param name="methodNode">The method syntax node</param>
    /// <param name="sourceText">The source text</param>
    /// <returns>Method source code</returns>
    string ExtractMethodCode(object methodNode, string sourceText);

    /// <summary>
    /// Calculates match confidence for a method against a search pattern
    /// </summary>
    /// <param name="methodName">Method name</param>
    /// <param name="methodCode">Method source code</param>
    /// <param name="searchPattern">Search pattern</param>
    /// <returns>Confidence score (0-100)</returns>
    int CalculateMatchConfidence(string methodName, string methodCode, string searchPattern);
}