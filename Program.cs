using DocuSync.AI.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

/// <summary>
/// Program entry point for the production-ready DocuSync.AI server.
/// </summary>
var builder = Host.CreateApplicationBuilder(args);

try
{
    // Load configuration
    builder.Configuration
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
        .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
        .AddEnvironmentVariables()
        .AddCommandLine(args);

    // Configure structured logging
    builder.Services.AddStructuredLogging(builder.Configuration as IConfiguration);

    // Configure all application services
    builder.Services
        .AddApplicationServices(builder.Configuration as IConfiguration)
        .AddApplicationHealthChecks()
        .ValidateConfiguration();

    // Configure MCP server with standard transport and auto-discovery of tools
    builder.Services
        .AddMcpServer()
        .WithStdioServerTransport()
        .WithToolsFromAssembly();

    var app = builder.Build();
    
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Starting DocuSync.AI Server v{Version} in {Environment} mode...", 
        builder.Configuration["Application:Version"], 
        builder.Environment.EnvironmentName);

    await app.RunAsync();
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Application startup failed: {ex.Message}");
    Environment.Exit(1);
}