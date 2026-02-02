# 02 - System Architecture

[← Back to Index](README.md) | [Previous: Overview](01-OVERVIEW.md) | [Next: Database →](03-DATABASE.md)

---

## 📑 Table of Contents

1. [Architectural Principles](#architectural-principles)
2. [Clean Architecture](#clean-architecture)
3. [Domain-Driven Design (DDD)](#domain-driven-design-ddd)
4. [CQRS Pattern](#cqrs-pattern)
5. [Microservices Architecture](#microservices-architecture)
6. [Communication Patterns](#communication-patterns)
7. [Scalability and Resilience](#scalability-and-resilience)

---

## 🏗️ Architectural Principles

### Core Principles

1. **Separation of Concerns** - Each layer has a single, well-defined responsibility
2. **Dependency Inversion** - Dependencies point inward (toward domain)
3. **Explicit Dependencies** - All dependencies are injected
4. **Testability** - All components are easily testable in isolation
5. **Domain-Centric** - Business logic is in the domain, not infrastructure

### Design Patterns Applied

- **Clean Architecture** - Layered architecture with dependency inversion
- **Domain-Driven Design (DDD)** - Rich domain model with ubiquitous language
- **CQRS** - Command Query Responsibility Segregation
- **Repository Pattern** - Data access abstraction
- **Unit of Work** - Transaction management
- **Domain Events** - Loose coupling between aggregates

---

## 🎯 Clean Architecture

### Layer Structure

```
┌─────────────────────────────────────────────┐
│          Presentation Layer                 │
│       (API Controllers, DTOs)               │
│                                             │
│  Dependencies: Application Layer            │
└──────────────┬──────────────────────────────┘
               │
               ▼
┌─────────────────────────────────────────────┐
│         Application Layer                   │
│   (Commands, Queries, Handlers)            │
│                                             │
│  Dependencies: Domain Layer                 │
└──────────────┬──────────────────────────────┘
               │
               ▼
┌─────────────────────────────────────────────┐
│           Domain Layer                      │
│  (Entities, Value Objects, Rules)          │
│                                             │
│  Dependencies: NONE                         │
└──────────────▲──────────────────────────────┘
               │
┌──────────────┴──────────────────────────────┐
│        Infrastructure Layer                 │
│  (Repositories, External Services)          │
│                                             │
│  Dependencies: Domain + Application         │
└─────────────────────────────────────────────┘
```

### Dependency Rules

1. **Domain Layer**
   - No dependencies on other layers
   - Pure business logic
   - Framework-independent

2. **Application Layer**
   - Depends only on Domain
   - Orchestrates use cases
   - Framework-agnostic

3. **Infrastructure Layer**
   - Depends on Domain and Application
   - Implements interfaces defined in Domain
   - Framework-specific code

4. **Presentation Layer**
   - Depends on Application
   - Entry point for requests
   - Framework-specific (ASP.NET Core)

---

## 🎨 Domain-Driven Design (DDD)

### Tactical Patterns

#### 1. Entities
Objects with identity that persist over time.

```csharp
public class CurrentAccount : Entity
{
    public AccountNumber AccountNumber { get; private set; }
    public string Name { get; private set; }
    public Document Document { get; private set; }
    public bool IsActive { get; private set; }
    
    // Rich domain behavior
    public void Deactivate()
    {
        if (!IsActive)
            throw new DomainException("Account already inactive");
            
        IsActive = false;
        AddDomainEvent(new AccountDeactivatedEvent(Id));
    }
}
```

#### 2. Value Objects
Immutable objects without identity, defined by their attributes.

```csharp
public sealed class Document : ValueObject
{
    public string Value { get; private set; }
    
    private Document(string value)
    {
        Value = value;
    }
    
    public static Document Create(string document)
    {
        if (string.IsNullOrWhiteSpace(document))
            throw new DomainException("Document cannot be empty");
            
        var cleaned = new string(document.Where(char.IsDigit).ToArray());
        
        if (!IsValid(cleaned))
            throw new DomainException("Invalid document");
            
        return new Document(cleaned);
    }
    
    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}
```

#### 3. Aggregates
Cluster of entities and value objects with a root entity.

```csharp
// CurrentAccount is the aggregate root
public class CurrentAccount : Entity, IAggregateRoot
{
    // Private collection ensures invariants
    private readonly List<Transaction> _transactions = new();
    public IReadOnlyCollection<Transaction> Transactions => _transactions.AsReadOnly();
    
    // All operations go through the aggregate root
    public void AddTransaction(TransactionType type, Money amount)
    {
        ValidateCanAddTransaction();
        
        var transaction = new Transaction(type, amount);
        _transactions.Add(transaction);
        
        AddDomainEvent(new TransactionAddedEvent(Id, transaction.Id));
    }
}
```

#### 4. Domain Events
Events that represent something that happened in the domain.

```csharp
public class AccountCreatedEvent : IDomainEvent
{
    public int AccountId { get; }
    public string AccountNumber { get; }
    public DateTime OccurredOn { get; }
    
    public AccountCreatedEvent(int accountId, string accountNumber)
    {
        AccountId = accountId;
        AccountNumber = accountNumber;
        OccurredOn = DateTime.UtcNow;
    }
}
```

#### 5. Repositories
Abstractions for accessing aggregates.

```csharp
public interface ICurrentAccountRepository
{
    Task<CurrentAccount> GetByIdAsync(int id);
    Task<CurrentAccount> GetByDocumentAsync(string document);
    Task AddAsync(CurrentAccount account);
    Task UpdateAsync(CurrentAccount account);
}
```

---

## ⚡ CQRS Pattern

### Command Query Responsibility Segregation

#### Philosophy
- **Commands:** Change state, don't return data
- **Queries:** Return data, don't change state

#### Implementation

**Command Side (Writes) - EF Core**
```csharp
public class CreateAccountCommand : ICommand
{
    public string Document { get; set; }
    public string Name { get; set; }
    public string Password { get; set; }
}

public class CreateAccountCommandHandler : ICommandHandler<CreateAccountCommand>
{
    private readonly WriteDbContext _writeContext;
    private readonly IPasswordHashService _passwordHasher;
    
    public async Task HandleAsync(CreateAccountCommand command)
    {
        var account = new CurrentAccount(
            Document.Create(command.Document),
            command.Name,
            _passwordHasher.HashPassword(command.Password)
        );
        
        _writeContext.Accounts.Add(account);
        await _writeContext.SaveChangesAsync();
    }
}
```

**Query Side (Reads) - Dapper**
```csharp
public class GetBalanceQuery : IQuery<BalanceResult>
{
    public int AccountId { get; set; }
}

public class GetBalanceQueryHandler : IQueryHandler<GetBalanceQuery, BalanceResult>
{
    private readonly IDbConnection _readConnection;
    
    public async Task<BalanceResult> HandleAsync(GetBalanceQuery query)
    {
        var sql = @"
            SELECT 
                ac.AccountNumber,
                ac.Name,
                COALESCE(SUM(CASE WHEN t.Type = 'C' THEN t.Amount ELSE 0 END), 0) -
                COALESCE(SUM(CASE WHEN t.Type = 'D' THEN t.Amount ELSE 0 END), 0) as Balance
            FROM CurrentAccount ac
            LEFT JOIN Transaction t ON t.AccountId = ac.Id
            WHERE ac.Id = @AccountId
            GROUP BY ac.AccountNumber, ac.Name";
            
        return await _readConnection.QueryFirstOrDefaultAsync<BalanceResult>(sql, 
            new { AccountId = query.AccountId });
    }
}
```

### Benefits

✅ **Optimized Performance** - Queries use raw SQL via Dapper  
✅ **Transactional Integrity** - Commands use EF Core with full ACID support  
✅ **Scalability** - Read and write databases can be scaled independently  
✅ **Clear Separation** - Different models for reading and writing  

---

## 🔧 Microservices Architecture

### Service Breakdown

#### 1. Current Account Service
**Port:** 5001  
**Responsibilities:**
- Account management (create, deactivate)
- User authentication
- Transaction processing (deposits, withdrawals)
- Balance inquiries

**Technology:**
- ASP.NET Core 9.0
- EF Core (writes)
- Dapper (reads)
- Redis (caching)
- Kafka (events)

#### 2. Transfer Service
**Port:** 5002  
**Responsibilities:**
- Inter-account transfers
- Transaction orchestration
- Rollback management
- Event publishing

**Technology:**
- ASP.NET Core 9.0
- EF Core (writes)
- Dapper (reads)
- Kafka (events)
- HTTP Client (Current Account API)

#### 3. Fee Service
**Port:** 5003  
**Responsibilities:**
- Fee calculation
- Asynchronous processing
- Fee application

**Technology:**
- ASP.NET Core 9.0
- Kafka (consumer/producer)
- Background services

### Inter-Service Communication

```
┌──────────────┐    HTTP/REST    ┌──────────────┐
│  Transfer    │────────────────▶│  Current     │
│  Service     │                 │  Account     │
└──────┬───────┘                 └──────┬───────┘
       │                                │
       │ Kafka                          │ Kafka
       │ (transfers-completed)          │ (fees-applied)
       ▼                                ▼
┌──────────────┐                ┌──────────────┐
│   Fee        │◀───────────────│  Current     │
│   Service    │  Kafka consume │  Account     │
└──────────────┘                └──────────────┘
```

---

## 🔗 Communication Patterns

### Synchronous Communication (HTTP/REST)

**When to use:**
- Real-time operations requiring immediate response
- Strong consistency requirements
- Request-response patterns

**Example:**
```csharp
// Transfer service calling Current Account
public class CurrentAccountClient
{
    private readonly HttpClient _httpClient;
    
    public async Task<bool> DebitAccountAsync(int accountId, decimal amount, string idempotencyKey)
    {
        var request = new
        {
            Type = "D",
            Amount = amount,
            RequestId = idempotencyKey
        };
        
        var response = await _httpClient.PostAsJsonAsync(
            $"/api/accounts/{accountId}/transactions", 
            request);
            
        return response.IsSuccessStatusCode;
    }
}
```

### Asynchronous Communication (Kafka)

**When to use:**
- Event-driven workflows
- Eventual consistency acceptable
- Decoupling services
- High throughput requirements

**Example:**
```csharp
// Publishing transfer completed event
public class TransferCompletedPublisher
{
    private readonly IProducer<string, TransferCompletedEvent> _producer;
    
    public async Task PublishAsync(TransferCompletedEvent evt)
    {
        await _producer.ProduceAsync("transfers-completed", 
            new Message<string, TransferCompletedEvent>
            {
                Key = evt.TransferId,
                Value = evt
            });
    }
}
```

---

## 🚀 Scalability and Resilience

### Horizontal Scaling

**Design for Scale:**
- Stateless services
- Externalized configuration
- Shared nothing architecture
- Database per service (optional)

**Docker Swarm Configuration:**
```yaml
deploy:
  replicas: 2
  resources:
    limits:
      cpus: '0.5'
      memory: 512M
    reservations:
      cpus: '0.25'
      memory: 256M
```

### Resilience Patterns

#### 1. Retry with Exponential Backoff
```csharp
public class ResilientHttpClient
{
    private readonly IAsyncPolicy<HttpResponseMessage> _retryPolicy;
    
    public ResilientHttpClient()
    {
        _retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt))
            );
    }
}
```

#### 2. Circuit Breaker
```csharp
private readonly IAsyncPolicy<HttpResponseMessage> _circuitBreakerPolicy = Policy
    .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
    .CircuitBreakerAsync(
        handledEventsAllowedBeforeBreaking: 3,
        durationOfBreak: TimeSpan.FromSeconds(30)
    );
```

#### 3. Timeout
```csharp
private readonly IAsyncPolicy<HttpResponseMessage> _timeoutPolicy = Policy
    .TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(5));
```

#### 4. Bulkhead Isolation
```csharp
private readonly IAsyncPolicy _bulkheadPolicy = Policy
    .BulkheadAsync(
        maxParallelization: 10,
        maxQueuingActions: 20
    );
```

### Idempotency

**Every write operation must be idempotent:**
```csharp
[HttpPost]
public async Task<IActionResult> ExecuteTransaction(
    [FromHeader(Name = "X-Idempotency-Key")] string idempotencyKey,
    [FromBody] TransactionRequest request)
{
    // Check if already processed
    var cached = await _idempotencyService.GetAsync(idempotencyKey);
    if (cached != null)
        return StatusCode(cached.StatusCode, cached.Response);
    
    // Process transaction
    var result = await _handler.HandleAsync(command);
    
    // Cache result
    await _idempotencyService.SetAsync(idempotencyKey, result, 204);
    
    return NoContent();
}
```

---

## 📊 Architecture Decision Records (ADRs)

### ADR-001: CQRS with EF Core + Dapper

**Decision:** Use EF Core for commands and Dapper for queries

**Rationale:**
- EF Core provides transaction support and change tracking for writes
- Dapper offers superior performance for reads
- Separation allows independent optimization

**Consequences:**
- ✅ Optimized performance for both reads and writes
- ✅ Clear separation of concerns
- ⚠️ More complex setup (two database contexts)
- ⚠️ Potential for eventual consistency

### ADR-002: Microservices over Monolith

**Decision:** Implement as microservices

**Rationale:**
- Independent scaling of services
- Technology flexibility
- Team autonomy
- Resilience (one service down doesn't affect others)

**Consequences:**
- ✅ Better scalability
- ✅ Independent deployments
- ⚠️ Increased complexity
- ⚠️ Network latency between services

### ADR-003: Kafka for Async Communication

**Decision:** Use Kafka for event streaming

**Rationale:**
- High throughput
- Event persistence
- Multiple consumers support
- Reliable delivery

**Consequences:**
- ✅ Decoupled services
- ✅ Event replay capability
- ⚠️ Operational complexity
- ⚠️ Eventual consistency

---

[← Back to Index](README.md) | [Previous: Overview](01-OVERVIEW.md) | [Next: Database →](03-DATABASE.md)