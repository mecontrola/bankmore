using BankMore.Services.Transfer.API.Application.Commands;
using BankMore.Services.Transfer.API.Application.Queries;
using BankMore.Services.Transfer.API.HealthChecks;
using BankMore.Services.Transfer.Domain.Repositories;
using BankMore.Services.Transfer.Infrastructure.Persistence;
using BankMore.Services.Transfer.Infrastructure.Persistence.Repositories;
using BankMore.Services.Transfer.Infrastructure.Services;
using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Infrastructure.Logging;
using BankMore.Shared.Infrastructure.Middleware;
using Confluent.Kafka;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using StackExchange.Redis;
using System.Text;

// Create bootstrap logger for startup logging
Log.Logger = SerilogConfiguration.CreateBootstrapLogger();

try
{
    Log.Information("Starting BankMore Transfer API");

    var builder = WebApplication.CreateBuilder(args);

    // Configure Serilog
    builder.ConfigureSerilog();

    // Configure services
    ConfigureServices(builder.Services, builder.Configuration);

    var app = builder.Build();

    // Configure middleware pipeline
    ConfigureMiddleware(app);

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

/// <summary>
/// Configures all application services and dependency injection.
/// </summary>
static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
{
    // Add controllers
    services.AddControllers();

    // Configure Swagger/OpenAPI
    ConfigureSwagger(services);

    // Configure JWT Authentication
    ConfigureAuthentication(services, configuration);

    // Configure Redis
    ConfigureRedis(services, configuration);

    // Configure Health Checks
    ConfigureHealthChecks(services);

    // Configure Database
    ConfigureDatabase(services, configuration);

    // Configure Infrastructure Services
    ConfigureInfrastructureServices(services, configuration);

    // Register Repositories
    services.AddScoped<ITransferRepository, TransferRepository>();
    services.AddScoped<ITransferReadRepository, TransferReadRepository>();
    services.AddScoped<IReadDbContext, DapperReadDbContext>();

    // Register Command and Query Handlers
    services.AddScoped<ICommandHandler<CreateTransferCommand, CreateTransferResult>, CreateTransferCommandHandler>();
    services.AddScoped<IQueryHandler<GetTransferQuery, GetTransferResult?>, GetTransferQueryHandler>();
}

/// <summary>
/// Configures Swagger/OpenAPI documentation.
/// </summary>
static void ConfigureSwagger(IServiceCollection services)
{
    services.AddEndpointsApiExplorer();
    services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "BankMore Transfer API",
            Version = "v1",
            Description = "API for managing fund transfers between current accounts in the BankMore digital banking platform.",
            Contact = new OpenApiContact
            {
                Name = "BankMore Support",
                Email = "support@bankmore.com"
            },
            License = new OpenApiLicense
            {
                Name = "Proprietary"
            }
        });

        // Add JWT authentication to Swagger
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter your JWT token in the format: Bearer {token}"
        });

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });

        // Add idempotency key header documentation
        options.AddSecurityDefinition("IdempotencyKey", new OpenApiSecurityScheme
        {
            Name = "X-Idempotency-Key",
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Description = "Unique idempotency key for write operations (required for POST transfers)"
        });
    });
}

/// <summary>
/// Configures JWT authentication.
/// </summary>
/// <remarks>
/// Requirements: 8.1, 8.4 - JWT authentication with configurable settings
/// </remarks>
static void ConfigureAuthentication(IServiceCollection services, IConfiguration configuration)
{
    var jwtSettings = configuration.GetSection("Jwt");
    var secretKey = jwtSettings["Secret"] ?? throw new InvalidOperationException("JWT Secret is not configured");
    var issuer = jwtSettings["Issuer"] ?? "BankMore";
    var audience = jwtSettings["Audience"] ?? "BankMore.API";

    services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = issuer,
            ValidAudience = audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ClockSkew = TimeSpan.Zero // No tolerance for token expiration
        };
    });

    services.AddAuthorization();
}

/// <summary>
/// Configures Redis for idempotency caching.
/// </summary>
static void ConfigureRedis(IServiceCollection services, IConfiguration configuration)
{
    var redisConnectionString = configuration.GetConnectionString("Redis");

    if (!string.IsNullOrEmpty(redisConnectionString))
    {
        try
        {
            services.AddSingleton<IConnectionMultiplexer>(sp =>
                ConnectionMultiplexer.Connect(redisConnectionString));
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to connect to Redis. Using in-memory idempotency service.");
        }
    }
    else
    {
        // For development without Redis, use in-memory implementation
        Log.Warning("Redis connection string not configured. Using in-memory idempotency service.");
    }
}

/// <summary>
/// Configures health checks for database, Redis, and Kafka connectivity.
/// </summary>
/// <remarks>
/// Requirements: 11.1, 11.2 - Health check endpoints for liveness and readiness
/// </remarks>
static void ConfigureHealthChecks(IServiceCollection services)
{
    services.AddHealthChecks()
        // Database health check - verifies SQLite connectivity
        .AddCheck<DatabaseHealthCheck>(
            "database",
            failureStatus: HealthStatus.Unhealthy,
            tags: ["db", "sql", "ready"])
        // Redis health check - verifies Redis cache connectivity
        .AddCheck<RedisHealthCheck>(
            "redis",
            failureStatus: HealthStatus.Degraded,
            tags: ["cache", "redis", "ready"])
        // Kafka health check - verifies Kafka broker connectivity
        .AddCheck<KafkaHealthCheck>(
            "kafka",
            failureStatus: HealthStatus.Degraded,
            tags: ["messaging", "kafka", "ready"]);
}

/// <summary>
/// Configures the middleware pipeline in the correct order.
/// </summary>
static void ConfigureMiddleware(WebApplication app)
{
    // Development-specific middleware
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "BankMore Transfer API v1");
            options.RoutePrefix = "swagger";
        });
    }

    // Middleware pipeline in correct order:
    // 1. CorrelationIdMiddleware - Extract or generate correlation ID for request tracing
    app.UseCorrelationId();

    // 2. ExceptionHandlingMiddleware - Catch and handle all exceptions with standardized responses
    app.UseExceptionHandling();

    // 3. AuditMiddleware - Capture audit information for write operations
    app.UseAuditLogging();

    // 4. IdempotencyMiddleware - Enforce idempotency for write operations
    app.UseIdempotency();

    // Standard ASP.NET Core middleware
    app.UseHttpsRedirection();

    // Authentication and Authorization
    app.UseAuthentication();
    app.UseAuthorization();

    // Map controllers
    app.MapControllers();

    // Map health check endpoints
    // /health - Liveness check (basic check that the service is running)
    // Requirements: 11.1 - THE Transfer_Service SHALL expose a /health endpoint for liveness checks
    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        Predicate = _ => false, // No dependency checks for liveness
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    });

    // /health/ready - Readiness check (includes all dependency checks)
    // Requirements: 11.2 - THE Transfer_Service SHALL expose a /health/ready endpoint that verifies database, Redis, and Kafka connectivity
    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready"),
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    });
}

/// <summary>
/// Configures the database context and migrations.
/// </summary>
static void ConfigureDatabase(IServiceCollection services, IConfiguration configuration)
{
    var connectionString = configuration.GetConnectionString("TransferDb")
        ?? "Data Source=transfer.db";

    services.AddDbContext<TransferWriteDbContext>(options =>
        options.UseSqlite(connectionString));
}

/// <summary>
/// Configures infrastructure services (HTTP clients, Kafka, Fee Calculator).
/// </summary>
static void ConfigureInfrastructureServices(IServiceCollection services, IConfiguration configuration)
{
    // Configure resilient HTTP client for Current Account API
    services.AddResilientCurrentAccountClient(configuration);

    // Configure Fee Calculator
    services.AddSingleton<IFeeCalculator, PercentageFeeCalculator>();

    // Configure Kafka Event Publisher
    var kafkaSettings = configuration.GetSection("Kafka").Get<KafkaSettings>() ?? new KafkaSettings
    {
        BootstrapServers = "localhost:9092",
        Topics = new KafkaTopics { TransfersCompleted = "transfers-completed" }
    };
    services.AddSingleton(kafkaSettings);

    var producerConfig = new ProducerConfig
    {
        BootstrapServers = kafkaSettings.BootstrapServers,
        Acks = Acks.All,
        EnableIdempotence = true
    };

    services.AddSingleton<IProducer<string, string>>(sp =>
        new ProducerBuilder<string, string>(producerConfig).Build());

    services.AddScoped<ITransferEventPublisher, KafkaTransferEventPublisher>();
}

// Make Program class accessible for integration tests
public partial class Program { }
