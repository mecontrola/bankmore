using BankMore.Services.CurrentAccount.API.Application.Commands;
using BankMore.Services.CurrentAccount.API.Application.Queries;
using BankMore.Services.CurrentAccount.API.HealthChecks;
using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Repositories;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Application.Services;
using BankMore.Shared.Infrastructure.Logging;
using BankMore.Shared.Infrastructure.Middleware;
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
    Log.Information("Starting BankMore Current Account API");

    var builder = WebApplication.CreateBuilder(args);

    // Configure Serilog
    builder.ConfigureSerilog();

    // Configure services
    ConfigureServices(builder.Services, builder.Configuration);

    var app = builder.Build();

    // Configure middleware pipeline
    ConfigureMiddleware(app);

    // Ensure database is created
    await EnsureDatabaseCreatedAsync(app);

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

    // Configure Database Contexts
    ConfigureDatabase(services, configuration);

    // Configure Redis
    ConfigureRedis(services, configuration);

    // Register Repositories
    RegisterRepositories(services);

    // Register Services
    RegisterServices(services, configuration);

    // Configure Health Checks
    ConfigureHealthChecks(services);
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
            Title = "BankMore Current Account API",
            Version = "v1",
            Description = "API for managing current accounts, transactions, and authentication in the BankMore digital banking platform.",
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
            Description = "Unique idempotency key for write operations (required for POST, PUT, PATCH, DELETE)"
        });
    });
}

/// <summary>
/// Configures JWT authentication.
/// </summary>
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
/// Configures database contexts for CQRS pattern.
/// </summary>
static void ConfigureDatabase(IServiceCollection services, IConfiguration configuration)
{
    var connectionString = configuration.GetConnectionString("BankMoreDb")
        ?? throw new InvalidOperationException("Connection string 'BankMoreDb' is not configured");

    // EF Core Write Context
    services.AddDbContext<BankMoreWriteDbContext>(options =>
        options.UseSqlite(connectionString));

    // Dapper Read Context
    services.AddScoped<IReadDbContext, DapperReadDbContext>();
}

/// <summary>
/// Configures Redis for idempotency caching.
/// </summary>
static void ConfigureRedis(IServiceCollection services, IConfiguration configuration)
{
    var redisConnectionString = configuration.GetConnectionString("Redis");

    if (!string.IsNullOrEmpty(redisConnectionString))
    {
        services.AddSingleton<IConnectionMultiplexer>(sp =>
            ConnectionMultiplexer.Connect(redisConnectionString));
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
/// Requirements: 13.3 - Health check endpoint shall verify database, Redis, and Kafka connectivity
/// </remarks>
static void ConfigureHealthChecks(IServiceCollection services)
{
    services.AddHealthChecks()
        // Database health check - verifies SQLite/Oracle connectivity
        .AddCheck<DatabaseHealthCheck>(
            "database",
            failureStatus: HealthStatus.Unhealthy,
            tags: ["db", "sql", "ready"])
        // Redis health check - verifies Redis cache connectivity
        .AddCheck<RedisHealthCheck>(
            "redis",
            failureStatus: HealthStatus.Degraded,
            tags: ["cache", "redis", "ready"])
        // Kafka health check - placeholder for future Kafka integration
        .AddCheck<KafkaHealthCheck>(
            "kafka",
            failureStatus: HealthStatus.Degraded,
            tags: ["messaging", "kafka", "ready"]);
}

/// <summary>
/// Registers repository implementations.
/// </summary>
static void RegisterRepositories(IServiceCollection services)
{
    // Write repository (EF Core)
    services.AddScoped<ICurrentAccountRepository, CurrentAccountRepository>();

    // Read repository (Dapper)
    services.AddScoped<ICurrentAccountReadRepository, CurrentAccountReadRepository>();
}

/// <summary>
/// Registers service implementations.
/// </summary>
static void RegisterServices(IServiceCollection services, IConfiguration configuration)
{
    // Password hashing service
    services.AddScoped<IPasswordHashService, Argon2PasswordHashService>();

    // JWT token service
    services.AddScoped<ITokenService, JwtTokenService>();

    // Idempotency service
    services.AddScoped<IIdempotencyService, RedisIdempotencyService>();

    // Audit service
    services.AddScoped<BankMore.Services.CurrentAccount.Infrastructure.Services.IAuditService, AuditService>();
    services.AddScoped<BankMore.Shared.Application.Services.IAuditService>(sp =>
        sp.GetRequiredService<BankMore.Services.CurrentAccount.Infrastructure.Services.IAuditService>());

    // Data export service
    services.AddScoped<IDataExportService, DataExportService>();

    // Command handlers
    services.AddScoped<ICommandHandler<CreateAccountCommand, CreateAccountResult>, CreateAccountCommandHandler>();
    services.AddScoped<ICommandHandler<LoginCommand, LoginResult>, LoginCommandHandler>();
    services.AddScoped<ICommandHandler<ExecuteTransactionCommand, ExecuteTransactionResult>, ExecuteTransactionCommandHandler>();

    // Query handlers
    services.AddScoped<IQueryHandler<GetBalanceQuery, GetBalanceResult>, GetBalanceQueryHandler>();
    services.AddScoped<IQueryHandler<GetTransactionsQuery, GetTransactionsResult>, GetTransactionsQueryHandler>();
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
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "BankMore Current Account API v1");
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
    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        Predicate = _ => false, // No dependency checks for liveness
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    });

    // /health/ready - Readiness check (includes all dependency checks)
    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready"),
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    });
}

/// <summary>
/// Ensures the database is created and migrations are applied.
/// </summary>
static async Task EnsureDatabaseCreatedAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<BankMoreWriteDbContext>();

    try
    {
        await dbContext.Database.EnsureCreatedAsync();
        Log.Information("Database initialized successfully");
    }
    catch (Exception ex)
    {
        Log.Error(ex, "Error initializing database");
        throw;
    }
}

// Make Program class accessible for integration tests
public partial class Program { }
