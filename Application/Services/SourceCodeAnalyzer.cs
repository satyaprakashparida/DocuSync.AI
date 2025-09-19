using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using DocuSync.AI.Application.Interfaces;
using DocuSync.AI.Common.Exceptions;
using DocuSync.AI.Common.Constants;
using DocuSync.AI.Domain.Models;
using Microsoft.Extensions.Logging;

namespace DocuSync.AI.Application.Services;

/// <summary>
/// Service for analyzing C# source code to find methods and patterns
/// </summary>
public class SourceCodeAnalyzer : ISourceCodeAnalyzer
{
    private readonly ILogger<SourceCodeAnalyzer> _logger;
    private readonly IFileSystemService _fileSystemService;

    /// <summary>
    /// Initializes a new instance of the <see cref="SourceCodeAnalyzer"/> class
    /// </summary>
    /// <param name="logger">Logger instance</param>
    /// <param name="fileSystemService">File system service</param>
    public SourceCodeAnalyzer(ILogger<SourceCodeAnalyzer> logger, IFileSystemService fileSystemService)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _fileSystemService = fileSystemService ?? throw new ArgumentNullException(nameof(fileSystemService));
    }

    /// <summary>
    /// Analyzes a C# source file for methods containing specific patterns
    /// </summary>
    /// <param name="filePath">Path to the source file</param>
    /// <param name="searchPattern">Pattern to search for</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of method information</returns>
    public async Task<IEnumerable<MethodInfo>> AnalyzeFileAsync(
        string filePath, 
        string searchPattern, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Starting analysis of file: {FilePath} with pattern: {SearchPattern}", 
                filePath, searchPattern);

            if (!_fileSystemService.FileExists(filePath))
            {
                throw new FileNotFoundException($"Source file not found: {filePath}");
            }

            var sourceCode = await _fileSystemService.ReadAllTextAsync(filePath, cancellationToken);
            
            if (string.IsNullOrWhiteSpace(sourceCode))
            {
                _logger.LogWarning("Source file is empty: {FilePath}", filePath);
                return Enumerable.Empty<MethodInfo>();
            }

            var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode, cancellationToken: cancellationToken);
            var root = await syntaxTree.GetRootAsync(cancellationToken);

            var methods = new List<MethodInfo>();
            var methodDeclarations = root.DescendantNodes().OfType<MethodDeclarationSyntax>();

            foreach (var method in methodDeclarations)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var methodInfo = AnalyzeMethod(method, sourceCode, searchPattern);
                if (methodInfo != null && methodInfo.MatchConfidence >= ApplicationConstants.Analysis.MinMatchConfidence)
                {
                    methods.Add(methodInfo);
                }
            }

            _logger.LogInformation("Analysis completed. Found {MethodCount} matching methods", methods.Count);
            return methods.OrderByDescending(m => m.MatchConfidence);
        }
        catch (Exception ex) when (!(ex is FileNotFoundException || ex is OperationCanceledException))
        {
            _logger.LogError(ex, "Error analyzing file: {FilePath}", filePath);
            throw new AnalysisException($"Failed to analyze file: {filePath}", ex);
        }
    }

    /// <summary>
    /// Extracts method source code from a syntax tree
    /// </summary>
    /// <param name="methodNode">The method syntax node</param>
    /// <param name="sourceText">The source text</param>
    /// <returns>Method source code</returns>
    public string ExtractMethodCode(object methodNode, string sourceText)
    {
        try
        {
            if (methodNode is MethodDeclarationSyntax method)
            {
                var span = method.Span;
                return sourceText.Substring(span.Start, span.Length);
            }

            return string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting method code");
            return string.Empty;
        }
    }

    /// <summary>
    /// Calculates match confidence for a method against a search pattern
    /// </summary>
    /// <param name="methodName">Method name</param>
    /// <param name="methodCode">Method source code</param>
    /// <param name="searchPattern">Search pattern</param>
    /// <returns>Confidence score (0-100)</returns>
    public int CalculateMatchConfidence(string methodName, string methodCode, string searchPattern)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(methodName) || string.IsNullOrWhiteSpace(searchPattern))
                return 0;

            var confidence = 0;
            var pattern = searchPattern.ToUpperInvariant();
            var nameUpper = methodName.ToUpperInvariant();
            var codeUpper = methodCode?.ToUpperInvariant() ?? string.Empty;

            // Method name exact match
            if (nameUpper.Contains(pattern))
            {
                confidence += 50;
                
                // Bonus for exact match
                if (nameUpper.Equals(pattern, StringComparison.OrdinalIgnoreCase))
                    confidence += 30;
            }

            // Variable or constant in method
            if (codeUpper.Contains($"RULETYPE.{pattern}"))
                confidence += 40;

            // String literal in method
            if (codeUpper.Contains($"\"{pattern}\"") || codeUpper.Contains($"'{pattern}'"))
                confidence += 20;

            // General code content match
            if (codeUpper.Contains(pattern))
                confidence += 10;

            // Comments match
            if (!string.IsNullOrEmpty(methodCode) && ExtractComments(methodCode).Any(c => c.ToUpperInvariant().Contains(pattern)))
                confidence += 15;

            return Math.Min(confidence, ApplicationConstants.Analysis.MaxMatchConfidence);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating match confidence");
            return 0;
        }
    }

    /// <summary>
    /// Analyzes a single method for pattern matches
    /// </summary>
    /// <param name="method">Method declaration syntax</param>
    /// <param name="sourceCode">Complete source code</param>
    /// <param name="searchPattern">Search pattern</param>
    /// <returns>Method information or null if no match</returns>
    private MethodInfo? AnalyzeMethod(MethodDeclarationSyntax method, string sourceCode, string searchPattern)
    {
        try
        {
            var methodName = method.Identifier.ValueText;
            var methodCode = ExtractMethodCode(method, sourceCode);
            var confidence = CalculateMatchConfidence(methodName, methodCode, searchPattern);

            if (confidence < ApplicationConstants.Analysis.MinMatchConfidence)
                return null;

            var lineSpan = method.GetLocation().GetLineSpan();

            return new MethodInfo
            {
                MethodName = methodName,
                MethodSignature = ExtractMethodSignature(method),
                MethodCode = methodCode,
                StartLine = lineSpan.StartLinePosition.Line + 1,
                EndLine = lineSpan.EndLinePosition.Line + 1,
                Documentation = ExtractDocumentation(method),
                Comments = ExtractComments(methodCode),
                MatchConfidence = confidence
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing method: {MethodName}", method.Identifier.ValueText);
            return null;
        }
    }

    /// <summary>
    /// Extracts method signature
    /// </summary>
    /// <param name="method">Method declaration</param>
    /// <returns>Method signature</returns>
    private static string ExtractMethodSignature(MethodDeclarationSyntax method)
    {
        return $"{method.Modifiers} {method.ReturnType} {method.Identifier}{method.ParameterList}";
    }

    /// <summary>
    /// Extracts XML documentation from method
    /// </summary>
    /// <param name="method">Method declaration</param>
    /// <returns>Documentation string</returns>
    private static string? ExtractDocumentation(MethodDeclarationSyntax method)
    {
        var documentationComment = method.GetLeadingTrivia()
            .FirstOrDefault(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || 
                                t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia));

        return documentationComment.IsKind(SyntaxKind.None) ? null : documentationComment.ToString().Trim();
    }

    /// <summary>
    /// Extracts comments from method code
    /// </summary>
    /// <param name="methodCode">Method source code</param>
    /// <returns>List of comments</returns>
    private static List<string> ExtractComments(string methodCode)
    {
        var comments = new List<string>();
        
        if (string.IsNullOrWhiteSpace(methodCode))
            return comments;

        try
        {
            var syntaxTree = CSharpSyntaxTree.ParseText(methodCode);
            var root = syntaxTree.GetRoot();

            var commentTrivia = root.DescendantTrivia()
                .Where(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) || 
                           t.IsKind(SyntaxKind.MultiLineCommentTrivia))
                .Select(t => t.ToString().Trim())
                .Where(c => !string.IsNullOrWhiteSpace(c));

            comments.AddRange(commentTrivia);
        }
        catch
        {
            // Ignore parsing errors for comment extraction
        }

        return comments;
    }
}