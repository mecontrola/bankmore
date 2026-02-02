using BankMore.Services.Fee.API.Application.Queries;
using BankMore.Services.Fee.API.HealthChecks;
using BankMore.Services.Fee.Domain.Repositories;
using BankMore.Services.Fee.Infrastructure.Persistence;
using BankMore.Services.Fee.Infrastructure.Persistence.Repositories;
using BankMore.Services.Fee.Infrastructure.Services;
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
using System.Text;

Log.Logger = SerilogConfiguration.CreateBootstrapLogger();

try
{
    Log.Information("Starting BankMore Fee API");

    var builder = WebApplication.CreateBuilder(args);
    builder.ConfigureSerilog();
    ConfigureServices(builder.Services, builder.Configuration);

    var app = builder.Build();

    // Initialize database
    await InitializeDatabaseAsync(app);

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

static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
{
    services.AddControllers();
    ConfigureSwagger(services);
    ConfigureAuthentication(services, configuration);
    ConfigureHealthChecks(services);
    ConfigureDatabase(services, configuration);
    ConfigureInfrastructureServices(services, configuration);

    // Register Repositories
    services.AddScoped<IFeeRepository, FeeRepository>();
    services.AddScoped<IFeeReadRepository, FeeReadRepository>();
    services.AddScoped<IReadDbContext, DapperReadDbContext>();

    // Register Query Handlers
    services.AddScoped<IQueryHandler<GetFeeQuery, GetFeeResult?>, GetFeeQueryHandler>();
}

static void ConfigureSwagger(IServiceCollection services)
{
    services.AddEndpointsApiExplorer();
    services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "BankMore Fee API",
            Version = "v1",
            Description = "API for managing transfer fees in the BankMore digital banking platform."
        });

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header
        });

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                },
                Array.Empty<string>()
            }
        });
    });
}

static void ConfigureAuthentication(IServiceCollection services, IConfiguration configuration)
{
    var jwtSettings = configuration.GetSection("Jwt");
    var secretKey = jwtSettings["Secret"] ?? throw new InvalidOperationException("JWT Secret is not configured");

    services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSettings["Issuer"] ?? "BankMore",
                ValidAudience = jwtSettings["Audience"] ?? "BankMore.API",
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                ClockSkew = TimeSpan.Zero
            };
        });

    services.AddAuthorization();
}

static void ConfigureHealthChecks(IServiceCollection services)
{
    services.AddHealthChecks()
        .AddCheck<DatabaseHealthCheck>("database", failureStatus: HealthStatus.Unhealthy, tags: ["db", "ready"])
        .AddCheck<KafkaHealthCheck>("kafka", failureStatus: HealthStatus.Degraded, tags: ["messaging", "ready"]);
}

static void ConfigureDatabase(IServiceCollection services, IConfiguration configuration)
{
    var connectionString = configuration.GetConnectionString("FeeDb") ?? "Data Source=fee.db";
    services.AddDbContext<FeeWriteDbContext>(options => options.UseSqlite(connectionString));
}

static void ConfigureInfrastructureServices(IServiceCollection services, IConfiguration configuration)
{
    services.AddResilientCurrentAccountClient(configuration);

    var kafkaSettings = configuration.GetSection("Kafka").Get<KafkaSettings>() ?? new KafkaSettings();
    services.AddSingleton(kafkaSettings);

    var consumerConfig = new ConsumerConfig
    {
        BootstrapServers = kafkaSettings.BootstrapServers,
        GroupId = kafkaSettings.GroupId,
        AutoOffsetReset = AutoOffsetReset.Earliest,
        EnableAutoCommit = false
    };

    services.AddSingleton(sp =>
        new ConsumerBuilder<string, string>(consumerConfig).Build());

    services.AddHostedService<FeeProcessorService>();
}

static void ConfigureMiddleware(WebApplication app)
{
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "BankMore Fee API v1");
            options.RoutePrefix = "swagger";
        });
    }

    app.UseCorrelationId();
    app.UseExceptionHandling();
    app.UseHttpsRedirection();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        Predicate = _ => false,
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    });

    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready"),
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    });
}

static async Task InitializeDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<FeeWriteDbContext>();
    await context.Database.EnsureCreatedAsync();
}

public partial class Program { }
