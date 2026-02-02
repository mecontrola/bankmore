-- Full Database Schema for BankMore Current Account Service
-- Description: Complete schema including all tables for SQLite
-- Date: 2024-01-01
-- Requirements: 7.1

-- ============================================
-- Table: CurrentAccount
-- Description: Main account table with holder information
-- ============================================
CREATE TABLE IF NOT EXISTS "CurrentAccount" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_CurrentAccount" PRIMARY KEY AUTOINCREMENT,
    "AccountId" TEXT NOT NULL,
    "AccountNumber" TEXT NOT NULL,
    "Name" TEXT NOT NULL,
    "Document" TEXT NOT NULL,
    "PasswordHash" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL DEFAULT 1,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NULL,
    "DeletedAt" TEXT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_CurrentAccount_AccountId" ON "CurrentAccount" ("AccountId");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_CurrentAccount_AccountNumber" ON "CurrentAccount" ("AccountNumber");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_CurrentAccount_Document" ON "CurrentAccount" ("Document");
CREATE INDEX IF NOT EXISTS "IX_CurrentAccount_IsActive" ON "CurrentAccount" ("IsActive");

-- ============================================
-- Table: Transaction
-- Description: Transaction records with AccountId, Type, Amount, etc.
-- ============================================
CREATE TABLE IF NOT EXISTS "Transaction" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Transaction" PRIMARY KEY AUTOINCREMENT,
    "AccountId" TEXT NOT NULL,
    "Type" TEXT NOT NULL CHECK ("Type" IN ('C', 'D')),
    "Amount" TEXT NOT NULL,
    "TransactionDate" TEXT NOT NULL,
    "RequestId" TEXT NOT NULL,
    "Description" TEXT NULL,
    CONSTRAINT "FK_Transaction_CurrentAccount_AccountId" FOREIGN KEY ("AccountId") REFERENCES "CurrentAccount" ("AccountId") ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_Transaction_AccountId" ON "Transaction" ("AccountId");
CREATE INDEX IF NOT EXISTS "IX_Transaction_TransactionDate" ON "Transaction" ("TransactionDate");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Transaction_RequestId" ON "Transaction" ("RequestId");

-- ============================================
-- Table: AuditLog
-- Description: Audit trail with Who, What, When, Where, Why, How, Signature
-- ============================================
CREATE TABLE IF NOT EXISTS "AuditLog" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_AuditLog" PRIMARY KEY AUTOINCREMENT,
    "Action" TEXT NOT NULL,
    "EntityType" TEXT NOT NULL,
    "EntityId" TEXT NOT NULL,
    "UserId" TEXT NULL,
    "UserName" TEXT NULL,
    "Timestamp" TEXT NOT NULL,
    "Changes" TEXT NULL,
    "IpAddress" TEXT NULL,
    "UserAgent" TEXT NULL,
    "CorrelationId" TEXT NULL,
    "Signature" TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS "IX_AuditLog_Action" ON "AuditLog" ("Action");
CREATE INDEX IF NOT EXISTS "IX_AuditLog_EntityType" ON "AuditLog" ("EntityType");
CREATE INDEX IF NOT EXISTS "IX_AuditLog_EntityId" ON "AuditLog" ("EntityId");
CREATE INDEX IF NOT EXISTS "IX_AuditLog_EntityType_EntityId" ON "AuditLog" ("EntityType", "EntityId");
CREATE INDEX IF NOT EXISTS "IX_AuditLog_UserId" ON "AuditLog" ("UserId");
CREATE INDEX IF NOT EXISTS "IX_AuditLog_Timestamp" ON "AuditLog" ("Timestamp");
CREATE INDEX IF NOT EXISTS "IX_AuditLog_CorrelationId" ON "AuditLog" ("CorrelationId");

-- ============================================
-- Table: Idempotency
-- Description: For idempotency key storage (24-hour cache)
-- ============================================
CREATE TABLE IF NOT EXISTS "Idempotency" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Idempotency" PRIMARY KEY,
    "ResponseBody" TEXT NOT NULL,
    "StatusCode" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "ExpiresAt" TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS "IX_Idempotency_CreatedAt" ON "Idempotency" ("CreatedAt");
CREATE INDEX IF NOT EXISTS "IX_Idempotency_ExpiresAt" ON "Idempotency" ("ExpiresAt");

-- ============================================
-- Table: DataProcessingConsent
-- Description: For LGPD consent records
-- ============================================
CREATE TABLE IF NOT EXISTS "DataProcessingConsent" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_DataProcessingConsent" PRIMARY KEY AUTOINCREMENT,
    "AccountId" TEXT NOT NULL,
    "LegalBasis" TEXT NOT NULL,
    "Purpose" TEXT NOT NULL,
    "ConsentDate" TEXT NOT NULL,
    "RevokedDate" TEXT NULL,
    "IsActive" INTEGER NOT NULL DEFAULT 1,
    "ConsentText" TEXT NULL,
    "IpAddress" TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS "IX_DataProcessingConsent_AccountId" ON "DataProcessingConsent" ("AccountId");
CREATE INDEX IF NOT EXISTS "IX_DataProcessingConsent_ConsentDate" ON "DataProcessingConsent" ("ConsentDate");
CREATE INDEX IF NOT EXISTS "IX_DataProcessingConsent_IsActive" ON "DataProcessingConsent" ("IsActive");
CREATE INDEX IF NOT EXISTS "IX_DataProcessingConsent_AccountId_IsActive" ON "DataProcessingConsent" ("AccountId", "IsActive");

-- ============================================
-- Migration History Table
-- Description: Tracks applied migrations
-- ============================================
CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);
