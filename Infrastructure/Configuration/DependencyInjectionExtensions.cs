using DocuSync.AI.Application.Interfaces;
using DocuSync.AI.Application.Services;
using DocuSync.AI.Infrastructure.Configuration;
using DocuSync.AI.Infrastructure.HealthChecks;
using DocuSync.AI.Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DocuSync.AI.Infrastructure.Configuration;

/// <summary>
/// Extension methods for dependency injection configuration
/// </summary>
public static class DependencyInjectionExtensions
{
    /// <summary>
    /// Adds application services to the dependency injection container
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configuration">Configuration</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Register configuration options
        services.Configure<ApplicationSettings>(configuration.GetSection(ApplicationSettings.SectionName));
        services.Configure<FileSettings>(configuration.GetSection(FileSettings.SectionName));
        services.Configure<AnalysisSettings>(configuration.GetSection(AnalysisSettings.SectionName));

        // Register application services
        services.AddScoped<IMethodAnalysisService, MethodAnalysisService>();
        services.AddScoped<ISourceCodeAnalyzer, SourceCodeAnalyzer>();
        services.AddScoped<IFileSystemService, FileSystemService>();

        return services;
    }

    /// <summary>
    /// Adds health checks to the dependency injection container
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddApplicationHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<FileSystemHealthCheck>("filesystem", tags: new[] { "filesystem" })
            .AddCheck<AnalysisServiceHealthCheck>("analysis", tags: new[] { "analysis" });

        return services;
    }

    /// <summary>
    /// Adds structured logging configuration
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configuration">Configuration</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddStructuredLogging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddLogging(builder =>
        {
            builder.AddConsole(options =>
            {
                options.LogToStandardErrorThreshold = LogLevel.Trace;
            });

            builder.AddDebug();
            
            // Add file logging if configured
            var logPath = configuration.GetValue<string>("Logging:FilePath");
            if (!string.IsNullOrEmpty(logPath))
            {
                // Note: In a real application, you might use Serilog or NLog here
                builder.AddFilter("Microsoft", LogLevel.Warning);
                builder.AddFilter("System", LogLevel.Warning);
            }
        });

        return services;
    }

    /// <summary>
    /// Validates configuration settings
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection ValidateConfiguration(this IServiceCollection services)
    {
        // Add configuration validation
        services.AddOptions<ApplicationSettings>()
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<FileSettings>()
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<AnalysisSettings>()
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}