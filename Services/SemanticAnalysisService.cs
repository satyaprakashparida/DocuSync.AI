using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace DocuSync.AI.Services
{
    /// <summary>
    /// Service for analyzing C# source code and extracting semantic information
    /// </summary>
    public interface ISemanticAnalysisService
    {
        Task<MethodAnalysis> AnalyzeMethodAsync(string sourceCode, string methodName);
        Task<List<MethodSummary>> ExtractAllMethodsAsync(string sourceCode);
        Task<BusinessLogicSummary> ExtractBusinessLogicAsync(string sourceCode, string methodName);
    }

    public class SemanticAnalysisService : ISemanticAnalysisService
    {
        private readonly ILogger<SemanticAnalysisService> _logger;

        public SemanticAnalysisService(ILogger<SemanticAnalysisService> logger)
        {
            _logger = logger;
        }

        public async Task<MethodAnalysis> AnalyzeMethodAsync(string sourceCode, string methodName)
        {
            try
            {
                var tree = CSharpSyntaxTree.ParseText(sourceCode);
                var compilation = CSharpCompilation.Create(
                    "analysis", 
                    new[] { tree },
                    new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) });

                var semanticModel = compilation.GetSemanticModel(tree);
                var root = await tree.GetRootAsync();

                var methodDeclaration = root
                    .DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .FirstOrDefault(m => m.Identifier.Text == methodName);

                if (methodDeclaration == null)
                {
                    throw new ArgumentException($"Method '{methodName}' not found in source code");
                }

                return new MethodAnalysis
                {
                    MethodName = methodName,
                    Signature = GetMethodSignature(methodDeclaration),
                    ReturnType = methodDeclaration.ReturnType.ToString(),
                    Parameters = ExtractParameters(methodDeclaration),
                    Documentation = ExtractDocumentation(methodDeclaration),
                    BusinessLogic = ExtractBusinessLogicAsync(methodDeclaration),
                    Dependencies = ExtractDependencies(methodDeclaration, semanticModel),
                    Complexity = CalculateComplexity(methodDeclaration),
                    LineCount = methodDeclaration.GetText().Lines.Count
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to analyze method {MethodName}", methodName);
                throw;
            }
        }

        public async Task<List<MethodSummary>> ExtractAllMethodsAsync(string sourceCode)
        {
            var tree = CSharpSyntaxTree.ParseText(sourceCode);
            var root = await tree.GetRootAsync();

            var methods = root
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Select(method => new MethodSummary
                {
                    Name = method.Identifier.Text,
                    Signature = GetMethodSignature(method),
                    IsPublic = method.Modifiers.Any(m => m.Text == "public"),
                    IsAsync = method.Modifiers.Any(m => m.Text == "async"),
                    ReturnType = method.ReturnType.ToString(),
                    LineCount = method.GetText().Lines.Count,
                    HasDocumentation = HasXmlDocumentation(method)
                })
                .ToList();

            return methods;
        }

        public async Task<BusinessLogicSummary> ExtractBusinessLogicAsync(string sourceCode, string methodName)
        {
            var tree = CSharpSyntaxTree.ParseText(sourceCode);
            var root = await tree.GetRootAsync();

            var method = root
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .FirstOrDefault(m => m.Identifier.Text == methodName);

            if (method == null) return new BusinessLogicSummary { Summary = "Method not found" };

            return ExtractBusinessLogicAsync(method);
        }

        private BusinessLogicSummary ExtractBusinessLogicAsync(MethodDeclarationSyntax method)
        {
            var summary = new BusinessLogicSummary();

            // Extract key business operations
            var invocations = method.DescendantNodes().OfType<InvocationExpressionSyntax>();
            var conditionals = method.DescendantNodes().OfType<IfStatementSyntax>();
            var loops = method.DescendantNodes().OfType<ForEachStatementSyntax>().Cast<StatementSyntax>()
                       .Concat(method.DescendantNodes().OfType<ForStatementSyntax>())
                       .Concat(method.DescendantNodes().OfType<WhileStatementSyntax>());

            // Analyze patterns
            summary.DatabaseOperations = invocations
                .Where(inv => IsKustoOrDatabaseOperation(inv))
                .Select(inv => inv.ToString())
                .ToList();

            summary.ValidationChecks = conditionals
                .Where(cond => IsValidationLogic(cond))
                .Select(cond => ExtractConditionSummary(cond))
                .ToList();

            summary.ExternalServiceCalls = invocations
                .Where(inv => IsExternalServiceCall(inv))
                .Select(inv => inv.ToString())
                .ToList();

            summary.ErrorHandlingApproach = ExtractErrorHandlingPattern(method);
            summary.PrimaryPurpose = InferPrimaryPurpose(method);

            return summary;
        }

        private string GetMethodSignature(MethodDeclarationSyntax method)
        {
            var modifiers = string.Join(" ", method.Modifiers.Select(m => m.Text));
            var returnType = method.ReturnType.ToString();
            var name = method.Identifier.Text;
            var parameters = string.Join(", ", method.ParameterList.Parameters.Select(p => $"{p.Type} {p.Identifier}"));
            
            return $"{modifiers} {returnType} {name}({parameters})".Trim();
        }

        private List<ParameterInfo> ExtractParameters(MethodDeclarationSyntax method)
        {
            return method.ParameterList.Parameters
                .Select(p => new ParameterInfo
                {
                    Name = p.Identifier.Text,
                    Type = p.Type?.ToString() ?? "unknown",
                    HasDefaultValue = p.Default != null,
                    DefaultValue = p.Default?.Value?.ToString()
                })
                .ToList();
        }

        private string ExtractDocumentation(MethodDeclarationSyntax method)
        {
            var documentationComment = method.GetLeadingTrivia()
                .FirstOrDefault(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) ||
                                   t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia));

            return documentationComment.ToString().Trim();
        }

        private List<string> ExtractDependencies(MethodDeclarationSyntax method, SemanticModel semanticModel)
        {
            var dependencies = new List<string>();

            // Extract field/property usages
            var memberAccess = method.DescendantNodes()
                .OfType<MemberAccessExpressionSyntax>()
                .Where(ma => ma.Expression is IdentifierNameSyntax)
                .Select(ma => ma.Expression.ToString())
                .Distinct()
                .ToList();

            dependencies.AddRange(memberAccess);

            // Extract method calls to other services
            var invocations = method.DescendantNodes()
                .OfType<InvocationExpressionSyntax>()
                .Select(inv => inv.Expression.ToString())
                .Where(expr => expr.Contains(".") && !expr.StartsWith("System."))
                .Distinct()
                .ToList();

            dependencies.AddRange(invocations);

            return dependencies.Distinct().ToList();
        }

        private int CalculateComplexity(MethodDeclarationSyntax method)
        {
            // Simple cyclomatic complexity calculation
            int complexity = 1; // Base complexity

            // Add 1 for each decision point
            complexity += method.DescendantNodes().OfType<IfStatementSyntax>().Count();
            complexity += method.DescendantNodes().OfType<SwitchStatementSyntax>().Count();
            complexity += method.DescendantNodes().OfType<ForStatementSyntax>().Count();
            complexity += method.DescendantNodes().OfType<ForEachStatementSyntax>().Count();
            complexity += method.DescendantNodes().OfType<WhileStatementSyntax>().Count();
            complexity += method.DescendantNodes().OfType<CatchClauseSyntax>().Count();

            return complexity;
        }

        private bool HasXmlDocumentation(MethodDeclarationSyntax method)
        {
            return method.GetLeadingTrivia()
                .Any(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) ||
                         t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia));
        }

        // Business logic analysis helpers
        private bool IsKustoOrDatabaseOperation(InvocationExpressionSyntax invocation)
        {
            var text = invocation.ToString().ToLower();
            return text.Contains("kusto") || text.Contains("executequery") || 
                   text.Contains("cosmos") || text.Contains("database");
        }

        private bool IsValidationLogic(IfStatementSyntax ifStatement)
        {
            var condition = ifStatement.Condition.ToString().ToLower();
            return condition.Contains("null") || condition.Contains("empty") || 
                   condition.Contains("valid") || condition.Contains("check");
        }

        private bool IsExternalServiceCall(InvocationExpressionSyntax invocation)
        {
            var text = invocation.ToString().ToLower();
            return text.Contains("client") || text.Contains("service") || 
                   text.Contains("api") || text.Contains("http");
        }

        private string ExtractConditionSummary(IfStatementSyntax ifStatement)
        {
            return ifStatement.Condition.ToString();
        }

        private string ExtractErrorHandlingPattern(MethodDeclarationSyntax method)
        {
            var tryStatements = method.DescendantNodes().OfType<TryStatementSyntax>();
            if (tryStatements.Any())
            {
                return "Try-Catch with structured error handling";
            }

            var throwStatements = method.DescendantNodes().OfType<ThrowStatementSyntax>();
            if (throwStatements.Any())
            {
                return "Exception throwing";
            }

            return "Basic error handling";
        }

        private string InferPrimaryPurpose(MethodDeclarationSyntax method)
        {
            var name = method.Identifier.Text.ToLower();
            
            if (name.Contains("verify") || name.Contains("validate"))
                return "Validation/Verification";
            if (name.Contains("get") || name.Contains("retrieve"))
                return "Data Retrieval";
            if (name.Contains("create") || name.Contains("generate"))
                return "Creation/Generation";
            if (name.Contains("update") || name.Contains("modify"))
                return "Data Modification";
            if (name.Contains("delete") || name.Contains("remove"))
                return "Data Deletion";
            if (name.Contains("process") || name.Contains("execute"))
                return "Processing/Execution";

            return "Business Logic";
        }
    }

    // Data models
    public class MethodAnalysis
    {
        public string MethodName { get; set; } = string.Empty;
        public string Signature { get; set; } = string.Empty;
        public string ReturnType { get; set; } = string.Empty;
        public List<ParameterInfo> Parameters { get; set; } = new();
        public string Documentation { get; set; } = string.Empty;
        public BusinessLogicSummary BusinessLogic { get; set; } = new();
        public List<string> Dependencies { get; set; } = new();
        public int Complexity { get; set; }
        public int LineCount { get; set; }
    }

    public class MethodSummary
    {
        public string Name { get; set; } = string.Empty;
        public string Signature { get; set; } = string.Empty;
        public bool IsPublic { get; set; }
        public bool IsAsync { get; set; }
        public string ReturnType { get; set; } = string.Empty;
        public int LineCount { get; set; }
        public bool HasDocumentation { get; set; }
    }

    public class BusinessLogicSummary
    {
        public string Summary { get; set; } = string.Empty;
        public string PrimaryPurpose { get; set; } = string.Empty;
        public List<string> DatabaseOperations { get; set; } = new();
        public List<string> ValidationChecks { get; set; } = new();
        public List<string> ExternalServiceCalls { get; set; } = new();
        public string ErrorHandlingApproach { get; set; } = string.Empty;
    }

    public class ParameterInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public bool HasDefaultValue { get; set; }
        public string? DefaultValue { get; set; }
    }
}