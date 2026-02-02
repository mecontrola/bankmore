# 10 - Testing Strategy

[← Back to Index](README.md) | [Previous: Infrastructure](09-INFRASTRUCTURE.md) | [Next: Execution Plan](11-EXECUTION-PLAN.md)

---

## 📑 Table of Contents

1. [Test Pyramid](#test-pyramid)
2. [Unit Tests](#unit-tests)
3. [Integration Tests](#integration-tests)
4. [E2E Tests](#e2e-tests)
5. [Test Coverage](#test-coverage)

---

## 🔺 Test Pyramid

```
        /\
       /  \
      / E2E \        <- Few (5-10%)
     /______\
    /        \
   / Integra  \     <- Some (20-30%)
  /    tion    \
 /_____________ \
/               \
/  Unit Tests    \   <- Many (60-70%)
/_________________\
```

### Coverage Goals

- **Unit Tests:** 90%+ for Domain and Application layers
- **Integration Tests:** 80%+ for API endpoints
- **E2E Tests:** Critical user flows
- **Overall:** 85%+ total coverage

---

## 🧪 Unit Tests

### Domain Layer

```csharp
public class CurrentAccountTests
{
    [Fact]
    public void Create_ValidData_ShouldSucceed()
    {
        // Arrange
        var document = Document.Create("12345678901");
        var name = "John Doe";
        var passwordHash = "hashed_password";
        
        // Act
        var account = new CurrentAccount(document, name, passwordHash);
        
        // Assert
        account.Should().NotBeNull();
        account.IsActive.Should().BeTrue();
        account.AccountNumber.Should().NotBeNull();
    }
    
    [Fact]
    public void Deactivate_ActiveAccount_ShouldSetInactive()
    {
        // Arrange
        var account = CreateValidAccount();
        
        // Act
        account.Deactivate();
        
        // Assert
        account.IsActive.Should().BeFalse();
    }
    
    [Fact]
    public void Deactivate_InactiveAccount_ShouldThrow()
    {
        // Arrange
        var account = CreateValidAccount();
        account.Deactivate();
        
        // Act & Assert
        Assert.Throws<DomainException>(() => account.Deactivate());
    }
}
```

### Application Layer (Handlers)

```csharp
public class CreateAccountCommandHandlerTests
{
    private readonly Mock<ICurrentAccountRepository> _repositoryMock;
    private readonly Mock<IPasswordHashService> _passwordHasherMock;
    private readonly CreateAccountCommandHandler _handler;
    
    public CreateAccountCommandHandlerTests()
    {
        _repositoryMock = new Mock<ICurrentAccountRepository>();
        _passwordHasherMock = new Mock<IPasswordHashService>();
        _handler = new CreateAccountCommandHandler(
            _repositoryMock.Object,
            _passwordHasherMock.Object);
    }
    
    [Fact]
    public async Task Handle_ValidCommand_ShouldCreateAccount()
    {
        // Arrange
        var command = new CreateAccountCommand
        {
            Document = "12345678901",
            Name = "John Doe",
            Password = "SecurePass@123"
        };
        
        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<string>()))
            .Returns("hashed_password");
        
        _repositoryMock
            .Setup(x => x.GetByDocumentAsync(It.IsAny<string>()))
            .ReturnsAsync((CurrentAccount)null);
        
        // Act
        await _handler.HandleAsync(command);
        
        // Assert
        _repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<CurrentAccount>()), 
            Times.Once);
    }
}
```

---

## 🔗 Integration Tests

### API Endpoint Tests

```csharp
public class AccountsControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    
    public AccountsControllerTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }
    
    [Fact]
    public async Task CreateAccount_ValidRequest_Returns201()
    {
        // Arrange
        var request = new
        {
            document = "12345678901",
            name = "John Doe",
            password = "SecurePass@123"
        };
        
        // Act
        var response = await _client.PostAsJsonAsync("/api/accounts", request);
        
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var account = await response.Content.ReadFromJsonAsync<AccountResponse>();
        account.Should().NotBeNull();
        account.AccountNumber.Should().NotBeNullOrEmpty();
    }
    
    [Fact]
    public async Task GetBalance_ValidToken_Returns200()
    {
        // Arrange
        var token = await GetValidTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", token);
        
        // Act
        var response = await _client.GetAsync("/api/accounts/1/balance");
        
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var balance = await response.Content.ReadFromJsonAsync<BalanceResponse>();
        balance.Should().NotBeNull();
        balance.Balance.Should().BeGreaterOrEqualTo(0);
    }
}
```

### Testcontainers

```csharp
public class DatabaseIntegrationTests : IAsyncLifetime
{
    private readonly IContainer _sqliteContainer;
    
    public DatabaseIntegrationTests()
    {
        _sqliteContainer = new ContainerBuilder()
            .WithImage("nouchka/sqlite3:latest")
            .WithPortBinding(5432, true)
            .Build();
    }
    
    public async Task InitializeAsync()
    {
        await _sqliteContainer.StartAsync();
    }
    
    public async Task DisposeAsync()
    {
        await _sqliteContainer.DisposeAsync();
    }
}
```

---

## 🎯 E2E Tests

### Complete Flow Test

```csharp
public class TransferWithFeeE2ETests
{
    [Fact]
    public async Task CompleteTransferFlow_ShouldApplyFee()
    {
        // 1. Create two accounts
        var account1 = await CreateAccountAsync("12345678901", "John Doe");
        var account2 = await CreateAccountAsync("98765432100", "Jane Smith");
        
        // 2. Deposit to account1
        await DepositAsync(account1.Id, 1000.00m);
        
        // 3. Execute transfer
        await TransferAsync(account1.Id, account2.AccountNumber, 500.00m);
        
        // Wait for fee processing
        await Task.Delay(TimeSpan.FromSeconds(5));
        
        // 4. Verify balances
        var balance1 = await GetBalanceAsync(account1.Id);
        var balance2 = await GetBalanceAsync(account2.Id);
        
        // Assertions
        balance1.Balance.Should().Be(498.00m); // 1000 - 500 - 2 (fee)
        balance2.Balance.Should().Be(500.00m);
    }
}
```

---

## 📊 Test Coverage

### Running Tests

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test /p:CollectCoverage=true /p:CoverageReportFormat=lcov

# Generate coverage report
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:coverage.lcov -targetdir:coverage-report
```

### Coverage Goals

| Layer | Target | Rationale |
|-------|--------|-----------|
| Domain | 95%+ | Critical business logic |
| Application | 90%+ | Use case orchestration |
| Infrastructure | 70%+ | External dependencies |
| API | 80%+ | Endpoint validation |
| **Overall** | **85%+** | Production quality |

---

[← Back to Index](README.md) | [Previous: Infrastructure](09-INFRASTRUCTURE.md) | [Next: Execution Plan](11-EXECUTION-PLAN.md)