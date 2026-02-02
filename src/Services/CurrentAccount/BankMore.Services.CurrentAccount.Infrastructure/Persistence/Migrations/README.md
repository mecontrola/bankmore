# Database Migrations

This folder contains database migrations for the BankMore Current Account Service.

## Overview

The migrations create the following tables:

1. **CurrentAccount** - Main account table with holder information
2. **Transaction** - Transaction records (credits and debits)
3. **AuditLog** - Audit trail for compliance (5W1H + signature)
4. **Idempotency** - Idempotency key storage for write operations
5. **DataProcessingConsent** - LGPD consent records

## Migration Files

### SQL Scripts (Manual Migrations)

- `00000000000001_InitialCreate.sql` - Creates CurrentAccount and Transaction tables
- `00000000000002_AddAuditLog.sql` - Creates AuditLog table
- `00000000000003_AddIdempotency.sql` - Creates Idempotency table
- `00000000000004_AddDataProcessingConsent.sql` - Creates DataProcessingConsent table
- `FullSchema.sql` - Complete schema in a single file

### EF Core Migrations

The project is configured to use EF Core migrations. The entity configurations are in:
- `Configurations/CurrentAccountConfiguration.cs`
- `Configurations/TransactionConfiguration.cs`
- `Configurations/AuditLogConfiguration.cs`
- `Configurations/IdempotencyRecordConfiguration.cs`
- `Configurations/DataProcessingConsentConfiguration.cs`

## Usage

### Option 1: Using DatabaseInitializer (Development)

For development with SQLite, use the `DatabaseInitializer` class:

```csharp
// In Program.cs or Startup.cs
var initializer = new DatabaseInitializer(dbContext, logger);
await initializer.InitializeAsync();
```

This will create the database and all tables based on the DbContext configuration.

### Option 2: Using EF Core Migrations (Production)

Generate migrations using the EF Core CLI:

```bash
# Navigate to the Infrastructure project
cd src/Services/CurrentAccount/BankMore.Services.CurrentAccount.Infrastructure

# Add a new migration
dotnet ef migrations add InitialCreate --startup-project ../BankMore.Services.CurrentAccount.API

# Apply migrations
dotnet ef database update --startup-project ../BankMore.Services.CurrentAccount.API
```

### Option 3: Using SQL Scripts

Execute the SQL scripts directly against the database:

```bash
# SQLite
sqlite3 bankmore.db < FullSchema.sql

# Or execute individual migrations in order
sqlite3 bankmore.db < 00000000000001_InitialCreate.sql
sqlite3 bankmore.db < 00000000000002_AddAuditLog.sql
sqlite3 bankmore.db < 00000000000003_AddIdempotency.sql
sqlite3 bankmore.db < 00000000000004_AddDataProcessingConsent.sql
```

## Table Schemas

### CurrentAccount

| Column | Type | Constraints |
|--------|------|-------------|
| Id | INTEGER | PRIMARY KEY AUTOINCREMENT |
| AccountId | TEXT | NOT NULL, UNIQUE |
| AccountNumber | TEXT | NOT NULL, UNIQUE |
| Name | TEXT | NOT NULL |
| Document | TEXT | NOT NULL, UNIQUE |
| PasswordHash | TEXT | NOT NULL |
| IsActive | INTEGER | NOT NULL, DEFAULT 1 |
| CreatedAt | TEXT | NOT NULL |
| UpdatedAt | TEXT | NULL |
| DeletedAt | TEXT | NULL |

### Transaction

| Column | Type | Constraints |
|--------|------|-------------|
| Id | INTEGER | PRIMARY KEY AUTOINCREMENT |
| AccountId | TEXT | NOT NULL, FK to CurrentAccount |
| Type | TEXT | NOT NULL, CHECK ('C' or 'D') |
| Amount | TEXT | NOT NULL |
| TransactionDate | TEXT | NOT NULL |
| RequestId | TEXT | NOT NULL, UNIQUE |
| Description | TEXT | NULL |

### AuditLog

| Column | Type | Constraints |
|--------|------|-------------|
| Id | INTEGER | PRIMARY KEY AUTOINCREMENT |
| Action | TEXT | NOT NULL |
| EntityType | TEXT | NOT NULL |
| EntityId | TEXT | NOT NULL |
| UserId | TEXT | NULL |
| UserName | TEXT | NULL |
| Timestamp | TEXT | NOT NULL |
| Changes | TEXT | NULL |
| IpAddress | TEXT | NULL |
| UserAgent | TEXT | NULL |
| CorrelationId | TEXT | NULL |
| Signature | TEXT | NOT NULL |

### Idempotency

| Column | Type | Constraints |
|--------|------|-------------|
| Id | TEXT | PRIMARY KEY |
| ResponseBody | TEXT | NOT NULL |
| StatusCode | INTEGER | NOT NULL |
| CreatedAt | TEXT | NOT NULL |
| ExpiresAt | TEXT | NOT NULL |

### DataProcessingConsent

| Column | Type | Constraints |
|--------|------|-------------|
| Id | INTEGER | PRIMARY KEY AUTOINCREMENT |
| AccountId | TEXT | NOT NULL |
| LegalBasis | TEXT | NOT NULL |
| Purpose | TEXT | NOT NULL |
| ConsentDate | TEXT | NOT NULL |
| RevokedDate | TEXT | NULL |
| IsActive | INTEGER | NOT NULL, DEFAULT 1 |
| ConsentText | TEXT | NULL |
| IpAddress | TEXT | NOT NULL |

## Requirements Traceability

- **Requirement 7.1**: EF Core for all command (write) operations with full transaction support
- **Requirement 11.1-11.3**: Audit log with 5W1H fields and digital signature
- **Requirement 6.3**: Idempotency key storage
- **Requirement 12.1**: LGPD consent recording
