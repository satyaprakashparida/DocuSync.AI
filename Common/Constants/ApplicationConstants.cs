namespace DocuSync.AI.Common.Constants;

/// <summary>
/// Application-wide constants
/// </summary>
public static class ApplicationConstants
{
    /// <summary>
    /// Default file paths and directories
    /// </summary>
    public static class FilePaths
    {
        public const string DefaultInputDirectory = "SourceServices";
        public const string SourceServicesDirectory = "SourceServices";
        public const string DemoInputDirectory = "DocuSyncAIDemo/input";
        public const string ServiceFilePattern = "*.cs";
        public static readonly string[] ServiceFileNames = new[]
        {
            "UARService.cs",
            "NHAService.cs", 
            "EARService.cs",
            "ScopingService.cs",
            "ComplianceCNAService.cs",
            "DataCollectionService.cs",
            "IdentityResolverService.cs",
            "LookBackService.cs",
            "OrchestrationService.cs"
        };
    }

    /// <summary>
    /// KPI-related constants
    /// </summary>
    public static class Kpi
    {
        public const int MinKpiNameLength = 3;
        public const int MaxKpiNameLength = 200;
        public const string KpiNamePattern = @"^[A-Za-z0-9_]+$";
    }

    /// <summary>
    /// Analysis configuration
    /// </summary>
    public static class Analysis
    {
        public const int MaxFileSize = 10 * 1024 * 1024; // 10MB
        public const int DefaultTimeout = 30000; // 30 seconds
        public const int MinMatchConfidence = 10;
        public const int MaxMatchConfidence = 100;
    }

    /// <summary>
    /// Logging-related constants
    /// </summary>
    public static class Logging
    {
        public const string ApplicationName = "DocuSync.AI";
        public const string AnalysisCategory = "Analysis";
        public const string SecurityCategory = "Security";
        public const string PerformanceCategory = "Performance";
    }
}