# Transfer Database Migrations

This directory contains SQL migration scripts for the Transfer database.

## Migration Files

| File | Description | Requirements |
|------|-------------|--------------|
| `00000000000001_InitialCreate.sql` | Creates the Transfer table with all columns and indexes | 1.5 |

## Schema Overview

### Transfer Table

The Transfer table stores all fund transfer records with the following columns:

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| Id | INTEGER | PRIMARY KEY AUTOINCREMENT | Auto-incremented primary key |
| TransferId | TEXT | NOT NULL UNIQUE | Unique transfer identifier (GUID) |
| SourceAccountId | TEXT | NOT NULL | Source account identifier (GUID) |
| SourceAccountNumber | TEXT | NOT NULL | Source account number |
| DestinationAccountNumber | TEXT | NOT NULL | Destination account number |
| Amount | REAL | NOT NULL CHECK(Amount > 0) | Transfer amount (must be positive) |
| Fee | REAL | NOT NULL CHECK(Fee >= 0) | Transfer fee (must be non-negative) |
| TotalAmount | REAL | NOT NULL CHECK(TotalAmount > 0) | Total amount (amount + fee) |
| Status | TEXT | NOT NULL DEFAULT 'Completed' | Transfer status (Completed, Failed, RolledBack) |
| TransferDate | TEXT | NOT NULL DEFAULT (datetime('now')) | Transfer date and time (UTC) |
| RequestId | TEXT | NOT NULL UNIQUE | Unique request identifier for idempotency |
| Description | TEXT | NULL | Optional transfer description |

### Indexes

| Index Name | Column(s) | Purpose |
|------------|-----------|---------|
| idx_transfer_transferid | TransferId | Fast lookup by transfer ID |
| idx_transfer_sourceaccountid | SourceAccountId | Query transfers by source account |
| idx_transfer_requestid | RequestId | Idempotency check |
| idx_transfer_date | TransferDate | Date-based queries |
| idx_transfer_status | Status | Status-based filtering |

## Usage

### Development (EF Core EnsureCreated)

For development, the `DatabaseInitializer.InitializeAsync()` method uses EF Core's `EnsureCreated()` to create the database schema based on the entity configurations.

### Production (EF Core Migrations)

For production, use EF Core migrations:

```bash
# Add a new migration
dotnet ef migrations add MigrationName --project src/Services/Transfer/BankMore.Services.Transfer.Infrastructure

# Apply migrations
dotnet ef database update --project src/Services/Transfer/BankMore.Services.Transfer.Infrastructure
```

## Connection String

The connection string is configured in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "TransferDb": "Data Source=transfer.db"
  }
}
```
