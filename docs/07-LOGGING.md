# 07 - Logging and Observability

[← Back to Index](README.md) | [Previous: LGPD](06-COMPLIANCE-LGPD.md) | [Next: Audit →](08-AUDIT.md)

---

## 📑 Table of Contents

1. [Serilog Configuration](#serilog-configuration)
2. [Correlation ID](#correlation-id)
3. [Structured Logging](#structured-logging)
4. [Log Levels](#log-levels)
5. [Sensitive Data Masking](#sensitive-data-masking)

---

## 📝 Serilog Configuration

### Program.cs Setup

```csharp
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName()
    .Enrich.WithThreadId()
    .Enrich.WithProperty("Application", "BankMore.CurrentAccount.API")
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff}] [{Level:u3}] [{CorrelationId}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File(
        path: "logs/bankmore-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30)
    .CreateLogger();

builder.Host.UseSerilog();
```

---

## 🔗 Correlation ID

### Middleware

```csharp
public class CorrelationIdMiddleware
{
    private const string CorrelationIdHeader = "X-Correlation-Id";
    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;
    
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = GetOrCreateCorrelationId(context);
        
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.Add(CorrelationIdHeader, correlationId);
            return Task.CompletedTask;
        });
        
        context.Items["CorrelationId"] = correlationId;
        
        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId
        }))
        {
            await _next(context);
        }
    }
    
    private string GetOrCreateCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(CorrelationIdHeader, out var correlationId))
            return correlationId.ToString();
        
        return Guid.NewGuid().ToString();
    }
}
```

---

## 📊 Structured Logging

### Best Practices

```csharp
// ✅ GOOD - Structured with parameters
_logger.LogInformation(
    "Account {AccountId} transferred {Amount} to {DestinationAccount}",
    accountId,
    amount,
    destinationAccount);

// ❌ BAD - String interpolation
_logger.LogInformation($"Account {accountId} transferred {amount}");
```

---

## 🎚️ Log Levels

| Level | When to Use | Example |
|-------|-------------|---------|
| Debug | Detailed diagnostic info | Variable values, method entry/exit |
| Information | General flow | Account created, transfer completed |
| Warning | Unexpected but handled | Invalid input, cache miss |
| Error | Error requiring attention | Database connection failed |
| Critical | System failure | Service down, data corruption |

---

## 🔒 Sensitive Data Masking

```csharp
public static class DataMasker
{
    public static string MaskDocument(string document)
    {
        if (string.IsNullOrEmpty(document) || document.Length < 6)
            return "***";
        
        return document.Substring(0, 3) + "***" + document.Substring(document.Length - 2);
    }
}

// Usage
_logger.LogInformation(
    "User {Document} logged in",
    DataMasker.MaskDocument(document)); // "123***01"
```

---

[← Back to Index](README.md) | [Previous: LGPD](06-COMPLIANCE-LGPD.md) | [Next: Audit →](08-AUDIT.md)