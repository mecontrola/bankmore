# 05 - Security and Authentication

[← Back to Index](README.md) | [Previous: API Specifications](04-API-SPECIFICATIONS.md) | [Next: LGPD Compliance →](06-COMPLIANCE-LGPD.md)

---

## 📑 Table of Contents

1. [Authentication](#authentication)
2. [Password Security](#password-security)
3. [JWT Configuration](#jwt-configuration)
4. [Idempotency](#idempotency)
5. [CORS Configuration](#cors-configuration)
6. [Rate Limiting](#rate-limiting)
7. [Security Best Practices](#security-best-practices)

---

## 🔐 Authentication

### JWT (JSON Web Token)

#### Configuration
```json
{
  "Jwt": {
    "SecretKey": "your-secret-key-minimum-32-characters",
    "Issuer": "BankMore",
    "Audience": "BankMore.API",
    "AccessTokenExpirationMinutes": 60,
    "RefreshTokenExpirationDays": 3
  }
}
```

#### Token Structure
```csharp
public class TokenResponse
{
    public string AccessToken { get; set; }
    public string RefreshToken { get; set; }
    public int ExpiresIn { get; set; }  // seconds
    public string TokenType { get; set; } = "Bearer";
}
```

#### Claims
```csharp
var claims = new[]
{
    new Claim(JwtRegisteredClaimNames.Sub, account.Id.ToString()),
    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
    new Claim("accountNumber", account.AccountNumber.Value),
    new Claim("name", account.Name),
    new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString())
};
```

#### Token Service Implementation
```csharp
public interface ITokenService
{
    Task<TokenResponse> GenerateTokenAsync(CurrentAccount account);
    Task<TokenResponse> RefreshTokenAsync(string refreshToken);
    Task<ClaimsPrincipal> ValidateTokenAsync(string token);
}

public class TokenService : ITokenService
{
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<TokenService> _logger;
    
    public async Task<TokenResponse> GenerateTokenAsync(CurrentAccount account)
    {
        var accessToken = GenerateAccessToken(account);
        var refreshToken = GenerateRefreshToken(account);
        
        _logger.LogInformation(
            "Tokens generated for account {AccountId}",
            account.Id);
        
        return new TokenResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = _jwtSettings.AccessTokenExpirationMinutes * 60,
            TokenType = "Bearer"
        };
    }
    
    private string GenerateAccessToken(CurrentAccount account)
    {
        var securityKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credentials = new SigningCredentials(
            securityKey, SecurityAlgorithms.HmacSha256);
        
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, account.Id.ToString()),
            new Claim("accountNumber", account.AccountNumber.Value),
            new Claim("name", account.Name)
        };
        
        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            signingCredentials: credentials
        );
        
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
```

---

## 🔒 Password Security

### Argon2id Implementation

**Why Argon2id?**
- Winner of Password Hashing Competition
- Resistant to GPU attacks
- Resistant to side-channel attacks
- Configurable memory and CPU requirements

#### Configuration
```csharp
public class Argon2PasswordHasher : IPasswordHashService
{
    private const int DegreeOfParallelism = 8;
    private const int MemorySize = 65536; // 64 MB
    private const int Iterations = 4;
    private const int HashLength = 32;
    private const int SaltLength = 16;
    
    public string HashPassword(string password)
    {
        var salt = GenerateSalt();
        
        var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            DegreeOfParallelism = DegreeOfParallelism,
            MemorySize = MemorySize,
            Iterations = Iterations,
            Salt = salt
        };
        
        var hash = argon2.GetBytes(HashLength);
        
        // Combine salt + hash for storage
        var combined = new byte[SaltLength + HashLength];
        Buffer.BlockCopy(salt, 0, combined, 0, SaltLength);
        Buffer.BlockCopy(hash, 0, combined, SaltLength, HashLength);
        
        return Convert.ToBase64String(combined);
    }
    
    public bool VerifyPassword(string password, string hashedPassword)
    {
        var combined = Convert.FromBase64String(hashedPassword);
        
        var salt = new byte[SaltLength];
        Buffer.BlockCopy(combined, 0, salt, 0, SaltLength);
        
        var storedHash = new byte[HashLength];
        Buffer.BlockCopy(combined, SaltLength, storedHash, 0, HashLength);
        
        var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            DegreeOfParallelism = DegreeOfParallelism,
            MemorySize = MemorySize,
            Iterations = Iterations,
            Salt = salt
        };
        
        var computedHash = argon2.GetBytes(HashLength);
        
        return CryptographicOperations.FixedTimeEquals(computedHash, storedHash);
    }
    
    private byte[] GenerateSalt()
    {
        return RandomNumberGenerator.GetBytes(SaltLength);
    }
}
```

#### Password Requirements
```csharp
public class PasswordValidator
{
    public static bool IsValid(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            return false;
        
        if (password.Length < 8)
            return false;
        
        bool hasUpper = password.Any(char.IsUpper);
        bool hasLower = password.Any(char.IsLower);
        bool hasDigit = password.Any(char.IsDigit);
        bool hasSpecial = password.Any(c => !char.IsLetterOrDigit(c));
        
        return hasUpper && hasLower && hasDigit && hasSpecial;
    }
}
```

---

## 🎫 JWT Configuration

### Middleware
```csharp
public class JwtMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<JwtMiddleware> _logger;
    
    public async Task InvokeAsync(
        HttpContext context,
        ITokenService tokenService)
    {
        var token = context.Request.Headers["Authorization"]
            .FirstOrDefault()?.Split(" ").Last();
        
        if (token != null)
        {
            try
            {
                var principal = await tokenService.ValidateTokenAsync(token);
                context.User = principal;
                
                _logger.LogDebug(
                    "Token validated for user {UserId}",
                    principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Token validation failed");
            }
        }
        
        await _next(context);
    }
}
```

### Controller Authorization
```csharp
[Authorize]
[ApiController]
[Route("api/accounts")]
public class AccountsController : ControllerBase
{
    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> CreateAccount(
        [FromBody] CreateAccountRequest request)
    {
        // Public endpoint
    }
    
    [HttpGet("{id}")]
    public async Task<IActionResult> GetAccount(int id)
    {
        // Protected endpoint - requires valid JWT
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        // ...
    }
}
```

---

## 🔄 Idempotency

### Middleware Implementation
```csharp
public class IdempotencyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IIdempotencyService _idempotencyService;
    private readonly ILogger<IdempotencyMiddleware> _logger;
    
    public async Task InvokeAsync(HttpContext context)
    {
        var idempotencyKey = context.Request.Headers["X-Idempotency-Key"]
            .FirstOrDefault();
        
        // Only for write operations
        if (!IsWriteOperation(context.Request.Method))
        {
            await _next(context);
            return;
        }
        
        if (string.IsNullOrEmpty(idempotencyKey))
        {
            _logger.LogWarning(
                "Idempotency key missing for {Method} {Path}",
                context.Request.Method,
                context.Request.Path);
            
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new
            {
                type = "MISSING_IDEMPOTENCY_KEY",
                message = "X-Idempotency-Key header is required for write operations"
            });
            return;
        }
        
        // Check cache
        var cached = await _idempotencyService.GetAsync(idempotencyKey);
        if (cached != null)
        {
            _logger.LogInformation(
                "Returning cached response for idempotency key {Key}",
                idempotencyKey);
            
            context.Response.StatusCode = cached.StatusCode;
            await context.Response.WriteAsync(cached.ResponseBody);
            return;
        }
        
        // Capture response
        var originalBodyStream = context.Response.Body;
        using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;
        
        await _next(context);
        
        // Cache successful responses
        if (context.Response.StatusCode >= 200 && context.Response.StatusCode < 300)
        {
            responseBody.Seek(0, SeekOrigin.Begin);
            var responseText = await new StreamReader(responseBody).ReadToEndAsync();
            responseBody.Seek(0, SeekOrigin.Begin);
            
            await _idempotencyService.SetAsync(
                idempotencyKey,
                responseText,
                context.Response.StatusCode,
                TimeSpan.FromHours(24)
            );
        }
        
        await responseBody.CopyToAsync(originalBodyStream);
    }
    
    private bool IsWriteOperation(string method)
    {
        return method is "POST" or "PUT" or "DELETE" or "PATCH";
    }
}
```

### Idempotency Service
```csharp
public interface IIdempotencyService
{
    Task<IdempotencyResult> GetAsync(string key);
    Task SetAsync(string key, string responseBody, int statusCode, TimeSpan expiration);
}

public class IdempotencyService : IIdempotencyService
{
    private readonly ICacheService _cache;
    private readonly ILogger<IdempotencyService> _logger;
    
    public async Task<IdempotencyResult> GetAsync(string key)
    {
        var cacheKey = $"idempotency:{key}";
        return await _cache.GetAsync<IdempotencyResult>(cacheKey);
    }
    
    public async Task SetAsync(
        string key,
        string responseBody,
        int statusCode,
        TimeSpan expiration)
    {
        var cacheKey = $"idempotency:{key}";
        var result = new IdempotencyResult
        {
            ResponseBody = responseBody,
            StatusCode = statusCode,
            Timestamp = DateTime.UtcNow
        };
        
        await _cache.SetAsync(cacheKey, result, expiration);
        
        _logger.LogInformation(
            "Cached idempotent response for key {Key}, expires in {Expiration}",
            key,
            expiration);
    }
}
```

---

## 🌐 CORS Configuration

### Setup
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("BankMorePolicy", policy =>
    {
        policy.WithOrigins(
                builder.Configuration.GetSection("CORS:AllowedOrigins")
                    .Get<string[]>())
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
              .WithExposedHeaders("X-Correlation-Id");
    });
});

// In Program.cs
app.UseCors("BankMorePolicy");
```

### Configuration
```json
{
  "CORS": {
    "AllowedOrigins": [
      "https://bankmore.com.br",
      "https://www.bankmore.com.br",
      "https://app.bankmore.com.br"
    ]
  }
}
```

⚠️ **NEVER use `WithOrigins("*")` in production!**

---

## ⏱️ Rate Limiting

### Configuration
```csharp
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.User.Identity?.Name ?? context.Request.Headers.Host.ToString(),
            factory: partition => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 100,
                QueueLimit = 10,
                Window = TimeSpan.FromMinutes(1)
            }));
    
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.StatusCode = 429;
        await context.HttpContext.Response.WriteAsync(
            "Too many requests. Please try again later.", token);
    };
});

app.UseRateLimiter();
```

---

## 🛡️ Security Best Practices

### 1. Input Validation
```csharp
// ALWAYS validate and sanitize input
public class CreateAccountRequest
{
    [Required]
    [StringLength(11, MinimumLength = 11)]
    [RegularExpression(@"^\d{11}$")]
    public string Document { get; set; }
    
    [Required]
    [StringLength(200, MinimumLength = 3)]
    public string Name { get; set; }
    
    [Required]
    [MinLength(8)]
    public string Password { get; set; }
}
```

### 2. SQL Injection Prevention
```csharp
// ✅ GOOD - Parameterized query
var account = await _context.Accounts
    .Where(a => a.Document == document)
    .FirstOrDefaultAsync();

// ❌ BAD - String interpolation (vulnerable to SQL injection)
var sql = $"SELECT * FROM Accounts WHERE Document = '{document}'";
```

### 3. Sensitive Data in Logs
```csharp
// ✅ GOOD - Masked sensitive data
_logger.LogInformation(
    "User {Document} logged in",
    MaskDocument(document)); // 123***89

// ❌ BAD - Full sensitive data
_logger.LogInformation(
    "User {Document} logged in",
    document); // 12345678901
```

### 4. HTTPS Only
```csharp
// Force HTTPS
builder.Services.AddHttpsRedirection(options =>
{
    options.RedirectStatusCode = StatusCodes.Status307TemporaryRedirect;
    options.HttpsPort = 443;
});

app.UseHttpsRedirection();
```

### 5. Security Headers
```csharp
app.Use(async (context, next) =>
{
    context.Response.Headers.Add("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Add("X-Frame-Options", "DENY");
    context.Response.Headers.Add("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Add("Referrer-Policy", "no-referrer");
    context.Response.Headers.Add(
        "Content-Security-Policy",
        "default-src 'self'");
    
    await next();
});
```

### 6. Secrets Management
```csharp
// ✅ GOOD - Environment variables
var jwtSecret = builder.Configuration["Jwt:SecretKey"];

// ❌ BAD - Hardcoded secrets
var jwtSecret = "my-super-secret-key";
```

---

[← Back to Index](README.md) | [Previous: API Specifications](04-API-SPECIFICATIONS.md) | [Next: LGPD Compliance →](06-COMPLIANCE-LGPD.md)