# 12 - Best Practices

[← Back to Index](README.md) | [Previous: Execution Plan](11-EXECUTION-PLAN.md)

---

## 📑 Table of Contents

1. [SOLID Principles](#solid-principles)
2. [Clean Code](#clean-code)
3. [Design Patterns](#design-patterns)
4. [Security Best Practices](#security-best-practices)
5. [Performance Best Practices](#performance-best-practices)

---

## 🎯 SOLID Principles

### S - Single Responsibility Principle

Each class should have one reason to change.

```csharp
// ✅ GOOD - Single responsibility
public class CpfValidator
{
    public bool IsValid(string cpf) { }
}

public class EmailService
{
    public Task SendAsync(string to, string subject, string body) { }
}

// ❌ BAD - Multiple responsibilities
public class UserService
{
    public bool ValidateCpf(string cpf) { }
    public Task SendEmail(string to, string subject) { }
    public void SaveToDatabase(User user) { }
}
```

### O - Open/Closed Principle

Open for extension, closed for modification.

```csharp
// ✅ GOOD - Extensible via interface
public interface IPasswordHashService
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
}

public class Argon2PasswordHasher : IPasswordHashService { }
public class BCryptPasswordHasher : IPasswordHashService { }
```

### L - Liskov Substitution Principle

Subtypes must be substitutable for their base types.

```csharp
// ✅ GOOD
public abstract class CommandHandler<TCommand> where TCommand : ICommand
{
    public abstract Task HandleAsync(TCommand command);
}

public class CreateAccountCommandHandler : CommandHandler<CreateAccountCommand>
{
    public override async Task HandleAsync(CreateAccountCommand command) { }
}
```

### I - Interface Segregation Principle

Many specific interfaces are better than one general interface.

```csharp
// ✅ GOOD - Segregated interfaces
public interface IReadRepository<T>
{
    Task<T> GetByIdAsync(int id);
    Task<IEnumerable<T>> GetAllAsync();
}

public interface IWriteRepository<T>
{
    Task AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(T entity);
}

// ❌ BAD - Fat interface
public interface IRepository<T>
{
    Task<T> GetByIdAsync(int id);
    Task<IEnumerable<T>> GetAllAsync();
    Task AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(T entity);
}
```

### D - Dependency Inversion Principle

Depend on abstractions, not concretions.

```csharp
// ✅ GOOD - Depends on abstraction
public class CreateAccountCommandHandler
{
    private readonly ICurrentAccountRepository _repository;
    private readonly IPasswordHashService _passwordHasher;
    
    public CreateAccountCommandHandler(
        ICurrentAccountRepository repository,
        IPasswordHashService passwordHasher)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
    }
}

// ❌ BAD - Depends on concrete class
public class CreateAccountCommandHandler
{
    private readonly CurrentAccountRepository _repository;
    
    public CreateAccountCommandHandler()
    {
        _repository = new CurrentAccountRepository(); // ❌ Hard dependency
    }
}
```

---

## ✨ Clean Code

### Naming

```csharp
// ✅ GOOD - Clear and descriptive
public async Task<CurrentAccount> GetAccountByDocumentAsync(string document)
{
    return await _repository.GetByDocumentAsync(document);
}

// ❌ BAD - Unclear abbreviations
public async Task<CurrentAccount> GetAcctByDocAsync(string doc)
{
    return await _repo.GetByDocAsync(doc);
}
```

### Functions

```csharp
// ✅ GOOD - Small and focused
public bool IsValidCpf(string cpf)
{
    if (string.IsNullOrWhiteSpace(cpf))
        return false;
    
    var cleaned = CleanCpf(cpf);
    return ValidateCpfChecksum(cleaned);
}

// ❌ BAD - Too long, multiple responsibilities
public bool ProcessAccount(string cpf, string name, string password)
{
    // 100+ lines of code doing multiple things
}
```

### Comments

```csharp
// ✅ GOOD - Comments explain WHY
public async Task<decimal> CalculateBalanceAsync(int accountId)
{
    // Using raw SQL for performance optimization
    // EF Core would generate N+1 queries here
    var sql = @"SELECT SUM(Amount) FROM Transactions WHERE AccountId = @AccountId";
    return await _connection.QuerySingleAsync<decimal>(sql, new { accountId });
}

// ❌ BAD - Comments explain WHAT (code should be self-explanatory)
// Get the account
var account = await _repository.GetByIdAsync(id);
```

---

## 🏗️ Design Patterns

### Repository Pattern

```csharp
public interface ICurrentAccountRepository
{
    Task<CurrentAccount> GetByIdAsync(int id);
    Task<CurrentAccount> GetByDocumentAsync(string document);
    Task AddAsync(CurrentAccount account);
    Task UpdateAsync(CurrentAccount account);
}
```

### Unit of Work Pattern

```csharp
public interface IUnitOfWork : IDisposable
{
    ICurrentAccountRepository Accounts { get; }
    ITransactionRepository Transactions { get; }
    Task<int> CommitAsync();
}
```

### Factory Pattern

```csharp
public class AccountNumberFactory
{
    private int _lastSequence = 0;
    
    public AccountNumber Create()
    {
        var sequence = Interlocked.Increment(ref _lastSequence);
        var formatted = $"{sequence:D4}-{DateTime.UtcNow.Ticks % 100000:D5}";
        return AccountNumber.Create(formatted);
    }
}
```

---

## 🔒 Security Best Practices

### Input Validation

```csharp
// ✅ ALWAYS validate input
public class CreateAccountCommandValidator : AbstractValidator<CreateAccountCommand>
{
    public CreateAccountCommandValidator()
    {
        RuleFor(x => x.Document)
            .NotEmpty()
            .Length(11)
            .Must(BeValidCpf);
        
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .Must(BeStrongPassword);
    }
}
```

### Sensitive Data

```csharp
// ✅ GOOD - Mask sensitive data in logs
_logger.LogInformation(
    "User {Document} logged in",
    MaskDocument(document)); // "123***01"

// ❌ BAD - Full sensitive data in logs
_logger.LogInformation(
    "User {Document} logged in",
    document); // "12345678901"
```

### SQL Injection Prevention

```csharp
// ✅ GOOD - Parameterized query
var account = await _connection.QuerySingleAsync<CurrentAccount>(
    "SELECT * FROM CurrentAccount WHERE Document = @Document",
    new { Document = document });

// ❌ BAD - String interpolation (SQL injection risk)
var sql = $"SELECT * FROM CurrentAccount WHERE Document = '{document}'";
```

---

## ⚡ Performance Best Practices

### Async/Await

```csharp
// ✅ GOOD - Properly async
public async Task<CurrentAccount> GetAccountAsync(int id)
{
    return await _repository.GetByIdAsync(id);
}

// ❌ BAD - Blocking async
public CurrentAccount GetAccount(int id)
{
    return _repository.GetByIdAsync(id).Result; // Deadlock risk!
}
```

### Caching

```csharp
// ✅ GOOD - Cache frequently accessed data
public async Task<decimal> GetBalanceAsync(int accountId)
{
    var cacheKey = $"balance:{accountId}";
    
    var cached = await _cache.GetAsync<decimal>(cacheKey);
    if (cached.HasValue)
        return cached.Value;
    
    var balance = await _repository.CalculateBalanceAsync(accountId);
    await _cache.SetAsync(cacheKey, balance, TimeSpan.FromSeconds(30));
    
    return balance;
}
```

### Database Queries

```csharp
// ✅ GOOD - Select only needed fields
var accounts = await _connection.QueryAsync<AccountSummary>(
    "SELECT Id, AccountNumber, Name FROM CurrentAccount WHERE IsActive = 1");

// ❌ BAD - Select all fields when not needed
var accounts = await _connection.QueryAsync<CurrentAccount>(
    "SELECT * FROM CurrentAccount WHERE IsActive = 1");
```

---

[← Back to Index](README.md) | [Previous: Execution Plan](11-EXECUTION-PLAN.md)