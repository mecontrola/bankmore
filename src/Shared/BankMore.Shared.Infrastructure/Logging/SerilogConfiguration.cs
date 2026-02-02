using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Json;
using System;

namespace BankMore.Shared.Infrastructure.Logging;

/// <summary>
/// Provides extension methods for configuring Serilog structured logging.
/// </summary>
/// <remarks>
/// Implements Requirement 2.4: THE System SHALL configure Serilog with structured logging, 
/// console and file sinks, and correlation ID enrichment.
/// Implements Requirement 2.5: WHEN logging sensitive data, THE System SHALL mask personal information.
/// </remarks>
public static class SerilogConfiguration
{
    /// <summary>
    /// Default log file path pattern for rolling daily files.
    /// </summary>
    public const string DefaultLogFilePath = "logs/bankmore-.log";

    /// <summary>
    /// Default retention period for log files in days.
    /// </summary>
    public const int DefaultRetainedFileCountLimit = 31;

    /// <summary>
    /// Default file size limit in bytes (100 MB).
    /// </summary>
    public const long DefaultFileSizeLimitBytes = 100 * 1024 * 1024;

    /// <summary>
    /// Configures Serilog with structured JSON logging, console and file sinks,
    /// and enrichment with machine name, environment name, and thread ID.
    /// </summary>
    /// <param name="builder">The WebApplicationBuilder to configure.</param>
    /// <param name="logFilePath">Optional custom log file path. Defaults to "logs/bankmore-.log".</param>
    /// <returns>The configured WebApplicationBuilder for method chaining.</returns>
    public static WebApplicationBuilder ConfigureSerilog(this WebApplicationBuilder builder, string? logFilePath = null)
    {
        var effectiveLogFilePath = logFilePath ?? DefaultLogFilePath;

        builder.Host.UseSerilog((context, services, configuration) =>
        {
            ConfigureLogger(configuration, context.HostingEnvironment.EnvironmentName, effectiveLogFilePath);
        });

        return builder;
    }

    /// <summary>
    /// Configures Serilog with structured JSON logging, console and file sinks,
    /// and enrichment with machine name, environment name, and thread ID.
    /// </summary>
    /// <param name="hostBuilder">The IHostBuilder to configure.</param>
    /// <param name="logFilePath">Optional custom log file path. Defaults to "logs/bankmore-.log".</param>
    /// <returns>The configured IHostBuilder for method chaining.</returns>
    public static IHostBuilder ConfigureSerilog(this IHostBuilder hostBuilder, string? logFilePath = null)
    {
        var effectiveLogFilePath = logFilePath ?? DefaultLogFilePath;

        hostBuilder.UseSerilog((context, services, configuration) =>
        {
            ConfigureLogger(configuration, context.HostingEnvironment.EnvironmentName, effectiveLogFilePath);
        });

        return hostBuilder;
    }

    /// <summary>
    /// Creates a bootstrap logger for use during application startup before the full configuration is available.
    /// </summary>
    /// <returns>A configured Serilog Logger instance.</returns>
    public static ILogger CreateBootstrapLogger()
        => new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithMachineName()
            .Enrich.WithThreadId()
            .WriteTo.Console(new JsonFormatter())
            .CreateBootstrapLogger();

    /// <summary>
    /// Configures the Serilog logger with all required settings.
    /// </summary>
    /// <param name="configuration">The LoggerConfiguration to configure.</param>
    /// <param name="environmentName">The current environment name (e.g., Development, Production).</param>
    /// <param name="logFilePath">The path pattern for log files.</param>
    private static void ConfigureLogger(LoggerConfiguration configuration, string environmentName, string logFilePath)
    {
        configuration
            // Set default minimum level
            .MinimumLevel.Information()

            // Configure minimum log levels per namespace
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
            .MinimumLevel.Override("Microsoft.AspNetCore.Authentication", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.AspNetCore.Authorization", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning)

            // BankMore namespaces get Information level for detailed logging
            .MinimumLevel.Override("BankMore", LogEventLevel.Information)

            // Enrich logs with contextual information
            .Enrich.FromLogContext()
            .Enrich.WithMachineName()
            .Enrich.WithEnvironmentName()
            .Enrich.WithThreadId()
            .Enrich.WithProperty("Application", "BankMore")
            .Enrich.WithProperty("Environment", environmentName)

            // Add sensitive data destructuring policy for automatic masking
            // Implements Requirement 2.5: mask personal information in logs
            .Destructure.With<SensitiveDataDestructuringPolicy>()

            // Console sink with JSON formatting for structured logging
            .WriteTo.Console(new JsonFormatter(renderMessage: true))

            // File sink with rolling daily files and JSON formatting
            .WriteTo.File(
                formatter: new JsonFormatter(renderMessage: true),
                path: logFilePath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: DefaultRetainedFileCountLimit,
                fileSizeLimitBytes: DefaultFileSizeLimitBytes,
                rollOnFileSizeLimit: true,
                shared: true,
                flushToDiskInterval: TimeSpan.FromSeconds(1)
            );
    }
}
