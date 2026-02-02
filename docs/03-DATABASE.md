# 03 - Database Design

[← Back to Index](README.md) | [Previous: Architecture](02-ARCHITECTURE.md) | [Next: API Specifications →](04-API-SPECIFICATIONS.md)

---

## 📑 Table of Contents

1. [Data Model Overview](#data-model-overview)
2. [Entity Relationship Diagram](#entity-relationship-diagram)
3. [Table Specifications](#table-specifications)
4. [SQL Scripts](#sql-scripts)
5. [Migration Strategy](#migration-strategy)
6. [Database Provider Abstraction](#database-provider-abstraction)

---

## 📊 Data Model Overview

### Design Principles

- **Normalized to 3NF** - Eliminate redundancy
- **Referential Integrity** - Foreign key constraints
- **Audit Trail** - Timestamp and user tracking
- **Soft Deletes** - Logical deletion with IsActive flag
- **Idempotency** - Unique constraint on RequestId

### Database Providers Supported

| Environment | Provider | Purpose |
|-------------|----------|---------|
| Development | SQLite | Local development, easy setup |
| Staging | SQLite or Oracle | Testing with realistic data |
| Production | Oracle | Enterprise-grade database |

---

## 🗄️ Entity Relationship Diagram

```
┌─────────────────────────────┐
│      CURRENTACCOUNT         │
├─────────────────────────────┤
│ Id (PK)                     │
│ AccountNumber (UNIQUE)      │
│ Name                        │
│ Document (UNIQUE)           │
│ PasswordHash                │
│ IsActive                    │
│ CreatedAt                   │
│ UpdatedAt                   │
│ DeletedAt                   │
└──────────┬──────────────────┘
           │
           │ 1:N
           │
           ▼
┌─────────────────────────────┐         ┌─────────────────────────────┐
│       TRANSACTION           │         │        TRANSFER             │
├─────────────────────────────┤         ├─────────────────────────────┤
│ Id (PK)                     │         │ Id (PK)                     │
│ AccountId (FK)              │         │ SourceAccountId (FK)        │
│ Type (C/D)                  │         │ DestinationAccountNumber    │
│ Amount                      │         │ Amount                      │
│ TransactionDate             │         │ TransferDate                │
│ RequestId (UNIQUE)          │         │ RequestId (UNIQUE)          │
│ Description                 │         │ Status                      │
└─────────────────────────────┘         └──────────┬──────────────────┘
                                                   │
                                                   │ 1:N
                                                   │
                                                   ▼
                                        ┌─────────────────────────────┐
                                        │          FEE                │
                                        ├─────────────────────────────┤
                                        │ Id (PK)                     │
                                        │ AccountId (FK)              │
                                        │ FeeAmount                   │
                                        │ FeeDate                     │
                                        │ TransferId                  │
                                        │ Description                 │
                                        └─────────────────────────────┘

┌─────────────────────────────┐         ┌─────────────────────────────┐
│       AUDITLOG              │         │      IDEMPOTENCY            │
├─────────────────────────────┤         ├─────────────────────────────┤
│ Id (PK)                     │         │ Id (PK)                     │
│ Action                      │         │ ResponseBody                │
│ EntityType                  │         │ StatusCode                  │
│ EntityId                    │         │ CreatedAt                   │
│ UserId                      │         │ ExpiresAt                   │
│ UserName                    │         └─────────────────────────────┘
│ Timestamp                   │
│ Changes (JSON)              │         ┌─────────────────────────────┐
│ IpAddress                   │         │  DATAPROCESSINGCONSENT      │
│ UserAgent                   │         ├─────────────────────────────┤
│ CorrelationId               │         │ Id (PK)                     │
│ Signature                   │         │ AccountId (FK)              │
└─────────────────────────────┘         │ LegalBasis                  │
                                        │ Purpose                     │
                                        │ ConsentDate                 │
                                        │ RevokedDate                 │
                                        │ IsActive                    │
                                        │ ConsentText                 │
                                        │ IpAddress                   │
                                        └─────────────────────────────┘
```

---

## 📋 Table Specifications

### CurrentAccount

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| Id | INTEGER/NUMBER(19) | PK, AUTO_INCREMENT | Primary key |
| AccountNumber | TEXT(20)/VARCHAR2(20) | UNIQUE, NOT NULL | Format: XXXX-XXXXX |
| Name | TEXT(200)/VARCHAR2(200) | NOT NULL | Account holder name |
| Document | TEXT(11)/VARCHAR2(11) | UNIQUE, NOT NULL | CPF (encrypted) |
| PasswordHash | TEXT(500)/VARCHAR2(500) | NOT NULL | Argon2id hash |
| IsActive | INTEGER(1)/NUMBER(1) | NOT NULL, DEFAULT 1 | Active flag |
| CreatedAt | TEXT/TIMESTAMP | NOT NULL, DEFAULT NOW | Creation timestamp |
| UpdatedAt | TEXT/TIMESTAMP | DEFAULT NOW | Last update |
| DeletedAt | TEXT/TIMESTAMP | NULL | Soft delete timestamp |

**Indexes:**
- idx_currentaccount_document (Document)
- idx_currentaccount_accountnumber (AccountNumber)
- idx_currentaccount_isactive (IsActive)

---

### Transaction

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| Id | INTEGER/NUMBER(19) | PK, AUTO_INCREMENT | Primary key |
| AccountId | INTEGER/NUMBER(19) | FK, NOT NULL | References CurrentAccount |
| Type | TEXT(1)/CHAR(1) | NOT NULL, CHECK IN ('C','D') | C=Credit, D=Debit |
| Amount | REAL/NUMBER(15,2) | NOT NULL, CHECK > 0 | Transaction amount |
| TransactionDate | TEXT/TIMESTAMP | NOT NULL, DEFAULT NOW | Transaction timestamp |
| RequestId | TEXT(100)/VARCHAR2(100) | UNIQUE, NOT NULL | Idempotency key |
| Description | TEXT(500)/VARCHAR2(500) | NULL | Optional description |

**Indexes:**
- idx_transaction_accountid (AccountId)
- idx_transaction_requestid (RequestId)
- idx_transaction_date (TransactionDate)

---

### Transfer

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| Id | INTEGER/NUMBER(19) | PK, AUTO_INCREMENT | Primary key |
| SourceAccountId | INTEGER/NUMBER(19) | FK, NOT NULL | Source account |
| DestinationAccountNumber | TEXT(20)/VARCHAR2(20) | NOT NULL | Destination account |
| Amount | REAL/NUMBER(15,2) | NOT NULL, CHECK > 0 | Transfer amount |
| TransferDate | TEXT/TIMESTAMP | NOT NULL, DEFAULT NOW | Transfer timestamp |
| RequestId | TEXT(100)/VARCHAR2(100) | UNIQUE, NOT NULL | Idempotency key |
| Status | TEXT(20)/VARCHAR2(20) | NOT NULL | Status (Completed, Failed, Rolled Back) |

**Indexes:**
- idx_transfer_sourceaccountid (SourceAccountId)
- idx_transfer_requestid (RequestId)
- idx_transfer_date (TransferDate)

---

### Fee

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| Id | INTEGER/NUMBER(19) | PK, AUTO_INCREMENT | Primary key |
| AccountId | INTEGER/NUMBER(19) | FK, NOT NULL | Account charged |
| FeeAmount | REAL/NUMBER(15,2) | NOT NULL, CHECK > 0 | Fee amount |
| FeeDate | TEXT/TIMESTAMP | NOT NULL, DEFAULT NOW | Fee timestamp |
| TransferId | TEXT(100)/VARCHAR2(100) | NOT NULL | Related transfer |
| Description | TEXT(500)/VARCHAR2(500) | NULL | Fee description |

**Indexes:**
- idx_fee_accountid (AccountId)
- idx_fee_transferid (TransferId)
- idx_fee_date (FeeDate)

---

## 📝 SQL Scripts

### SQLite (Development/Staging)

```sql
-- CurrentAccount Table
CREATE TABLE IF NOT EXISTS CurrentAccount (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AccountNumber TEXT NOT NULL UNIQUE,
    Name TEXT NOT NULL,
    Document TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    IsActive INTEGER NOT NULL DEFAULT 1,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT DEFAULT (datetime('now')),
    DeletedAt TEXT NULL
);

CREATE INDEX idx_currentaccount_document ON CurrentAccount(Document);
CREATE INDEX idx_currentaccount_accountnumber ON CurrentAccount(AccountNumber);
CREATE INDEX idx_currentaccount_isactive ON CurrentAccount(IsActive);

-- Transaction Table
CREATE TABLE IF NOT EXISTS Transaction (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AccountId INTEGER NOT NULL,
    Type TEXT NOT NULL CHECK(Type IN ('C', 'D')),
    Amount REAL NOT NULL CHECK(Amount > 0),
    TransactionDate TEXT NOT NULL DEFAULT (datetime('now')),
    RequestId TEXT NOT NULL UNIQUE,
    Description TEXT NULL,
    FOREIGN KEY (AccountId) REFERENCES CurrentAccount(Id)
);

CREATE INDEX idx_transaction_accountid ON Transaction(AccountId);
CREATE INDEX idx_transaction_requestid ON Transaction(RequestId);
CREATE INDEX idx_transaction_date ON Transaction(TransactionDate);

-- Transfer Table
CREATE TABLE IF NOT EXISTS Transfer (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SourceAccountId INTEGER NOT NULL,
    DestinationAccountNumber TEXT NOT NULL,
    Amount REAL NOT NULL CHECK(Amount > 0),
    TransferDate TEXT NOT NULL DEFAULT (datetime('now')),
    RequestId TEXT NOT NULL UNIQUE,
    Status TEXT NOT NULL DEFAULT 'Completed',
    FOREIGN KEY (SourceAccountId) REFERENCES CurrentAccount(Id)
);

CREATE INDEX idx_transfer_sourceaccountid ON Transfer(SourceAccountId);
CREATE INDEX idx_transfer_requestid ON Transfer(RequestId);
CREATE INDEX idx_transfer_date ON Transfer(TransferDate);

-- Fee Table
CREATE TABLE IF NOT EXISTS Fee (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AccountId INTEGER NOT NULL,
    FeeAmount REAL NOT NULL CHECK(FeeAmount > 0),
    FeeDate TEXT NOT NULL DEFAULT (datetime('now')),
    TransferId TEXT NOT NULL,
    Description TEXT NULL,
    FOREIGN KEY (AccountId) REFERENCES CurrentAccount(Id)
);

CREATE INDEX idx_fee_accountid ON Fee(AccountId);
CREATE INDEX idx_fee_transferid ON Fee(TransferId);
CREATE INDEX idx_fee_date ON Fee(FeeDate);

-- AuditLog Table
CREATE TABLE IF NOT EXISTS AuditLog (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Action TEXT NOT NULL,
    EntityType TEXT NOT NULL,
    EntityId TEXT NOT NULL,
    UserId TEXT NOT NULL,
    UserName TEXT NOT NULL,
    Timestamp TEXT NOT NULL DEFAULT (datetime('now')),
    Changes TEXT NOT NULL,
    IpAddress TEXT NOT NULL,
    UserAgent TEXT NOT NULL,
    CorrelationId TEXT NOT NULL,
    Signature TEXT NOT NULL
);

CREATE INDEX idx_auditlog_entitytype ON AuditLog(EntityType);
CREATE INDEX idx_auditlog_entityid ON AuditLog(EntityId);
CREATE INDEX idx_auditlog_userid ON AuditLog(UserId);
CREATE INDEX idx_auditlog_timestamp ON AuditLog(Timestamp);

-- Idempotency Table
CREATE TABLE IF NOT EXISTS Idempotency (
    Id TEXT PRIMARY KEY,
    ResponseBody TEXT NOT NULL,
    StatusCode INTEGER NOT NULL,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    ExpiresAt TEXT NOT NULL
);

CREATE INDEX idx_idempotency_expiresat ON Idempotency(ExpiresAt);

-- DataProcessingConsent Table (LGPD)
CREATE TABLE IF NOT EXISTS DataProcessingConsent (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AccountId INTEGER NOT NULL,
    LegalBasis TEXT NOT NULL,
    Purpose TEXT NOT NULL,
    ConsentDate TEXT NOT NULL DEFAULT (datetime('now')),
    RevokedDate TEXT NULL,
    IsActive INTEGER NOT NULL DEFAULT 1,
    ConsentText TEXT NOT NULL,
    IpAddress TEXT NOT NULL,
    FOREIGN KEY (AccountId) REFERENCES CurrentAccount(Id)
);

CREATE INDEX idx_consent_accountid ON DataProcessingConsent(AccountId);
CREATE INDEX idx_consent_isactive ON DataProcessingConsent(IsActive);
```

### Oracle (Production)

```sql
-- Sequences
CREATE SEQUENCE SEQ_CURRENTACCOUNT START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE SEQ_TRANSACTION START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE SEQ_TRANSFER START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE SEQ_FEE START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE SEQ_AUDITLOG START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE SEQ_CONSENT START WITH 1 INCREMENT BY 1;

-- CurrentAccount Table
CREATE TABLE CurrentAccount (
    Id NUMBER(19) PRIMARY KEY,
    AccountNumber VARCHAR2(20) NOT NULL UNIQUE,
    Name VARCHAR2(200) NOT NULL,
    Document VARCHAR2(11) NOT NULL UNIQUE,
    PasswordHash VARCHAR2(500) NOT NULL,
    IsActive NUMBER(1) DEFAULT 1 NOT NULL,
    CreatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP NOT NULL,
    UpdatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    DeletedAt TIMESTAMP NULL
);

CREATE INDEX IDX_CURRENTACCOUNT_DOCUMENT ON CurrentAccount(Document);
CREATE INDEX IDX_CURRENTACCOUNT_ACCOUNTNUMBER ON CurrentAccount(AccountNumber);
CREATE INDEX IDX_CURRENTACCOUNT_ISACTIVE ON CurrentAccount(IsActive);

-- Transaction Table
CREATE TABLE Transaction (
    Id NUMBER(19) PRIMARY KEY,
    AccountId NUMBER(19) NOT NULL,
    Type CHAR(1) NOT NULL CHECK(Type IN ('C', 'D')),
    Amount NUMBER(15,2) NOT NULL CHECK(Amount > 0),
    TransactionDate TIMESTAMP DEFAULT CURRENT_TIMESTAMP NOT NULL,
    RequestId VARCHAR2(100) NOT NULL UNIQUE,
    Description VARCHAR2(500) NULL,
    CONSTRAINT FK_TRANSACTION_ACCOUNT FOREIGN KEY (AccountId) 
        REFERENCES CurrentAccount(Id)
);

CREATE INDEX IDX_TRANSACTION_ACCOUNTID ON Transaction(AccountId);
CREATE INDEX IDX_TRANSACTION_REQUESTID ON Transaction(RequestId);
CREATE INDEX IDX_TRANSACTION_DATE ON Transaction(TransactionDate);

-- Transfer Table
CREATE TABLE Transfer (
    Id NUMBER(19) PRIMARY KEY,
    SourceAccountId NUMBER(19) NOT NULL,
    DestinationAccountNumber VARCHAR2(20) NOT NULL,
    Amount NUMBER(15,2) NOT NULL CHECK(Amount > 0),
    TransferDate TIMESTAMP DEFAULT CURRENT_TIMESTAMP NOT NULL,
    RequestId VARCHAR2(100) NOT NULL UNIQUE,
    Status VARCHAR2(20) DEFAULT 'Completed' NOT NULL,
    CONSTRAINT FK_TRANSFER_ACCOUNT FOREIGN KEY (SourceAccountId) 
        REFERENCES CurrentAccount(Id)
);

CREATE INDEX IDX_TRANSFER_SOURCEACCOUNTID ON Transfer(SourceAccountId);
CREATE INDEX IDX_TRANSFER_REQUESTID ON Transfer(RequestId);
CREATE INDEX IDX_TRANSFER_DATE ON Transfer(TransferDate);

-- Fee Table
CREATE TABLE Fee (
    Id NUMBER(19) PRIMARY KEY,
    AccountId NUMBER(19) NOT NULL,
    FeeAmount NUMBER(15,2) NOT NULL CHECK(FeeAmount > 0),
    FeeDate TIMESTAMP DEFAULT CURRENT_TIMESTAMP NOT NULL,
    TransferId VARCHAR2(100) NOT NULL,
    Description VARCHAR2(500) NULL,
    CONSTRAINT FK_FEE_ACCOUNT FOREIGN KEY (AccountId) 
        REFERENCES CurrentAccount(Id)
);

CREATE INDEX IDX_FEE_ACCOUNTID ON Fee(AccountId);
CREATE INDEX IDX_FEE_TRANSFERID ON Fee(TransferId);
CREATE INDEX IDX_FEE_DATE ON Fee(FeeDate);

-- AuditLog Table
CREATE TABLE AuditLog (
    Id NUMBER(19) PRIMARY KEY,
    Action VARCHAR2(100) NOT NULL,
    EntityType VARCHAR2(100) NOT NULL,
    EntityId VARCHAR2(100) NOT NULL,
    UserId VARCHAR2(100) NOT NULL,
    UserName VARCHAR2(200) NOT NULL,
    Timestamp TIMESTAMP DEFAULT CURRENT_TIMESTAMP NOT NULL,
    Changes CLOB NOT NULL,
    IpAddress VARCHAR2(50) NOT NULL,
    UserAgent VARCHAR2(500) NOT NULL,
    CorrelationId VARCHAR2(100) NOT NULL,
    Signature VARCHAR2(500) NOT NULL
);

CREATE INDEX IDX_AUDITLOG_ENTITYTYPE ON AuditLog(EntityType);
CREATE INDEX IDX_AUDITLOG_ENTITYID ON AuditLog(EntityId);
CREATE INDEX IDX_AUDITLOG_USERID ON AuditLog(UserId);
CREATE INDEX IDX_AUDITLOG_TIMESTAMP ON AuditLog(Timestamp);

-- Idempotency Table
CREATE TABLE Idempotency (
    Id VARCHAR2(100) PRIMARY KEY,
    ResponseBody CLOB NOT NULL,
    StatusCode NUMBER(3) NOT NULL,
    CreatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP NOT NULL,
    ExpiresAt TIMESTAMP NOT NULL
);

CREATE INDEX IDX_IDEMPOTENCY_EXPIRESAT ON Idempotency(ExpiresAt);

-- DataProcessingConsent Table
CREATE TABLE DataProcessingConsent (
    Id NUMBER(19) PRIMARY KEY,
    AccountId NUMBER(19) NOT NULL,
    LegalBasis VARCHAR2(50) NOT NULL,
    Purpose VARCHAR2(500) NOT NULL,
    ConsentDate TIMESTAMP DEFAULT CURRENT_TIMESTAMP NOT NULL,
    RevokedDate TIMESTAMP NULL,
    IsActive NUMBER(1) DEFAULT 1 NOT NULL,
    ConsentText CLOB NOT NULL,
    IpAddress VARCHAR2(50) NOT NULL,
    CONSTRAINT FK_CONSENT_ACCOUNT FOREIGN KEY (AccountId) 
        REFERENCES CurrentAccount(Id)
);

CREATE INDEX IDX_CONSENT_ACCOUNTID ON DataProcessingConsent(AccountId);
CREATE INDEX IDX_CONSENT_ISACTIVE ON DataProcessingConsent(IsActive);
```

---

## 🔄 Migration Strategy

### EF Core Migrations

#### Initial Setup
```bash
# Add EF Core tools
dotnet tool install --global dotnet-ef

# Create initial migration
dotnet ef migrations add InitialCreate \
    --project src/Services/CurrentAccount/BankMore.CurrentAccount.Infrastructure \
    --startup-project src/Services/CurrentAccount/BankMore.CurrentAccount.API

# Apply migration
dotnet ef database update \
    --project src/Services/CurrentAccount/BankMore.CurrentAccount.Infrastructure \
    --startup-project src/Services/CurrentAccount/BankMore.CurrentAccount.API
```

#### Configuration
```csharp
public class CurrentAccountDbContext : DbContext
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(CurrentAccountDbContext).Assembly);
    }
}

public class CurrentAccountConfiguration : IEntityTypeConfiguration<CurrentAccount>
{
    public void Configure(EntityTypeBuilder<CurrentAccount> builder)
    {
        builder.ToTable("CurrentAccount");
        
        builder.HasKey(a => a.Id);
        
        builder.Property(a => a.AccountNumber)
            .HasMaxLength(20)
            .IsRequired();
        
        builder.HasIndex(a => a.AccountNumber).IsUnique();
        builder.HasIndex(a => a.Document).IsUnique();
        builder.HasIndex(a => a.IsActive);
        
        builder.Property(a => a.Document)
            .HasConversion(
                v => v.Value,
                v => Document.Create(v))
            .HasMaxLength(11)
            .IsRequired();
        
        builder.Ignore(a => a.DomainEvents);
    }
}
```

---

## 🔀 Database Provider Abstraction

### Configuration
```csharp
public static class DatabaseConfiguration
{
    public static IServiceCollection AddDatabaseServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var provider = configuration["DatabaseProvider"];
        
        switch (provider?.ToLower())
        {
            case "sqlite":
                services.AddDbContext<WriteDbContext>(options =>
                    options.UseSqlite(
                        configuration.GetConnectionString("WriteConnection")));
                break;
                
            case "oracle":
                services.AddDbContext<WriteDbContext>(options =>
                    options.UseOracle(
                        configuration.GetConnectionString("WriteConnection")));
                break;
                
            default:
                throw new InvalidOperationException(
                    $"Unsupported database provider: {provider}");
        }
        
        return services;
    }
}
```

### appsettings.json
```json
{
  "DatabaseProvider": "SQLite",
  "ConnectionStrings": {
    "WriteConnection": "Data Source=bankmore-write.db",
    "ReadConnection": "Data Source=bankmore-read.db"
  }
}
```

---

[← Back to Index](README.md) | [Previous: Architecture](02-ARCHITECTURE.md) | [Next: API Specifications →](04-API-SPECIFICATIONS.md)