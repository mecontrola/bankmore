# 08 - Audit Trail

[← Back to Index](README.md) | [Previous: Logging](07-LOGGING.md) | [Next: Infrastructure →](09-INFRASTRUCTURE.md)

---

## 📑 Table of Contents

1. [Audit Overview](#audit-overview)
2. [Audit Log Entity](#audit-log-entity)
3. [Audit Service](#audit-service)
4. [EF Core Integration](#ef-core-integration)
5. [Digital Signatures](#digital-signatures)

---

## 📝 Audit Overview

### What to Audit

✅ Account creation/deletion  
✅ All transactions (deposits, withdrawals)  
✅ All transfers  
✅ Fee applications  
✅ Password changes  
✅ Login attempts  
✅ Data exports (LGPD)  
✅ Consent changes  

### Audit Information (5W1H)

- **Who:** UserId, UserName
- **What:** Action, EntityType, EntityId, Changes
- **When:** Timestamp
- **Where:** IpAddress, UserAgent
- **How:** CorrelationId, Signature

---

## 🗄️ Audit Log Entity

```csharp
public class AuditLog : Entity
{
    public string Action { get; private set; }
    public string EntityType { get; private set; }
    public string EntityId { get; private set; }
    public string UserId { get; private set; }
    public string UserName { get; private set; }
    public DateTime Timestamp { get; private set; }
    public string Changes { get; private set; } // JSON
    public string IpAddress { get; private set; }
    public string UserAgent { get; private set; }
    public string CorrelationId { get; private set; }
    public string Signature { get; private set; } // HMAC-SHA256
    
    public static AuditLog Create(
        string action,
        string entityType,
        string entityId,
        string userId,
        string userName,
        string changes,
        string ipAddress,
        string userAgent,
        string correlationId)
    {
        var audit = new AuditLog
        {
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            UserId = userId,
            UserName = userName,
            Timestamp = DateTime.UtcNow,
            Changes = changes,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            CorrelationId = correlationId
        };
        
        audit.Signature = audit.GenerateSignature();
        
        return audit;
    }
    
    private string GenerateSignature()
    {
        var data = $"{Action}|{EntityType}|{EntityId}|{UserId}|{Timestamp:O}|{Changes}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes("YourSecretKey"));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToBase64String(hash);
    }
    
    public bool VerifySignature()
    {
        var expectedSignature = GenerateSignature();
        return Signature == expectedSignature;
    }
}
```

---

## 🔧 Audit Service

```csharp
public interface IAuditService
{
    Task LogAsync(AuditLog auditLog);
    Task<IEnumerable<AuditLog>> GetAuditTrailAsync(string entityType, string entityId);
    Task<IEnumerable<AuditLog>> GetUserActivityAsync(string userId, DateTime from, DateTime to);
}

public class AuditService : IAuditService
{
    private readonly WriteDbContext _context;
    private readonly ILogger<AuditService> _logger;
    
    public async Task LogAsync(AuditLog auditLog)
    {
        try
        {
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();
            
            _logger.LogInformation(
                "Audit log created: {Action} on {EntityType}/{EntityId} by {UserId}",
                auditLog.Action,
                auditLog.EntityType,
                auditLog.EntityId,
                auditLog.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create audit log");
            // CRITICAL: Never throw - audit failures should not break operations
        }
    }
    
    public async Task<IEnumerable<AuditLog>> GetAuditTrailAsync(
        string entityType, 
        string entityId)
    {
        return await _context.AuditLogs
            .Where(a => a.EntityType == entityType && a.EntityId == entityId)
            .OrderByDescending(a => a.Timestamp)
            .ToListAsync();
    }
}
```

---

## 🔗 EF Core Integration

### Automatic Auditing on SaveChanges

```csharp
public class WriteDbContext : DbContext
{
    public override async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        var auditEntries = OnBeforeSaveChanges();
        var result = await base.SaveChangesAsync(cancellationToken);
        await OnAfterSaveChanges(auditEntries);
        return result;
    }
    
    private List<AuditEntry> OnBeforeSaveChanges()
    {
        ChangeTracker.DetectChanges();
        var auditEntries = new List<AuditEntry>();
        
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is AuditLog || 
                entry.State == EntityState.Detached || 
                entry.State == EntityState.Unchanged)
                continue;
            
            var auditEntry = new AuditEntry(entry)
            {
                TableName = entry.Entity.GetType().Name,
                UserId = GetCurrentUserId(),
                UserName = GetCurrentUserName(),
                IpAddress = GetCurrentIpAddress(),
                CorrelationId = GetCorrelationId()
            };
            
            auditEntries.Add(auditEntry);
            
            foreach (var property in entry.Properties)
            {
                if (property.IsTemporary)
                {
                    auditEntry.TemporaryProperties.Add(property);
                    continue;
                }
                
                string propertyName = property.Metadata.Name;
                
                if (property.Metadata.IsPrimaryKey())
                {
                    auditEntry.KeyValues[propertyName] = property.CurrentValue;
                    continue;
                }
                
                switch (entry.State)
                {
                    case EntityState.Added:
                        auditEntry.NewValues[propertyName] = property.CurrentValue;
                        break;
                    
                    case EntityState.Deleted:
                        auditEntry.OldValues[propertyName] = property.OriginalValue;
                        break;
                    
                    case EntityState.Modified:
                        if (property.IsModified)
                        {
                            auditEntry.OldValues[propertyName] = property.OriginalValue;
                            auditEntry.NewValues[propertyName] = property.CurrentValue;
                        }
                        break;
                }
            }
        }
        
        return auditEntries;
    }
    
    private async Task OnAfterSaveChanges(List<AuditEntry> auditEntries)
    {
        foreach (var auditEntry in auditEntries)
        {
            var auditLog = AuditLog.Create(
                action: auditEntry.State.ToString(),
                entityType: auditEntry.TableName,
                entityId: JsonSerializer.Serialize(auditEntry.KeyValues),
                userId: auditEntry.UserId,
                userName: auditEntry.UserName,
                changes: JsonSerializer.Serialize(new
                {
                    Old = auditEntry.OldValues,
                    New = auditEntry.NewValues
                }),
                ipAddress: auditEntry.IpAddress,
                userAgent: "System",
                correlationId: auditEntry.CorrelationId
            );
            
            await _auditService.LogAsync(auditLog);
        }
    }
}
```

---

## 🔐 Digital Signatures

### HMAC-SHA256 Signature

Ensures audit log immutability.

```csharp
private string GenerateSignature()
{
    var data = $"{Action}|{EntityType}|{EntityId}|{UserId}|{Timestamp:O}|{Changes}";
    
    // Use secure secret from configuration
    var secret = _configuration["Audit:SigningSecret"];
    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
    
    var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
    return Convert.ToBase64String(hash);
}

public bool VerifySignature()
{
    var expectedSignature = GenerateSignature();
    
    // Constant-time comparison to prevent timing attacks
    return CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(Signature),
        Encoding.UTF8.GetBytes(expectedSignature)
    );
}
```

### Periodic Verification

Run background job to verify all signatures:

```csharp
public class AuditVerificationService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
            
            var auditLogs = await _context.AuditLogs
                .Where(a => a.Timestamp > DateTime.UtcNow.AddDays(-1))
                .ToListAsync(stoppingToken);
            
            foreach (var log in auditLogs)
            {
                if (!log.VerifySignature())
                {
                    _logger.LogCritical(
                        "AUDIT TAMPERING DETECTED: AuditLog {Id}",
                        log.Id);
                }
            }
        }
    }
}
```

---

## 📊 Audit Reports

### Get Audit Trail for Entity

```csharp
GET /api/admin/audit?entityType=CurrentAccount&entityId=1
```

### Get User Activity

```csharp
GET /api/admin/audit/users/123?from=2026-01-01&to=2026-01-31
```

### Retention Policy

- **Audit Logs:** 7 years minimum (legal requirement)
- **Archive:** Move old logs to cold storage after 1 year
- **Verification:** Daily signature verification

---

[← Back to Index](README.md) | [Previous: Logging](07-LOGGING.md) | [Next: Infrastructure →](09-INFRASTRUCTURE.md)