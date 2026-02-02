-- Migration: InitialCreate
-- Description: Creates the initial database schema for CurrentAccount and Transaction tables
-- Date: 2024-01-01
-- Requirements: 7.1

-- Create CurrentAccount table
CREATE TABLE IF NOT EXISTS "CurrentAccount" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_CurrentAccount" PRIMARY KEY AUTOINCREMENT,
    "AccountId" TEXT NOT NULL,
    "AccountNumber" TEXT NOT NULL,
    "Name" TEXT NOT NULL,
    "Document" TEXT NOT NULL,
    "PasswordHash" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NULL,
    "DeletedAt" TEXT NULL
);

-- Create unique indexes for CurrentAccount
CREATE UNIQUE INDEX IF NOT EXISTS "IX_CurrentAccount_AccountId" ON "CurrentAccount" ("AccountId");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_CurrentAccount_AccountNumber" ON "CurrentAccount" ("AccountNumber");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_CurrentAccount_Document" ON "CurrentAccount" ("Document");
CREATE INDEX IF NOT EXISTS "IX_CurrentAccount_IsActive" ON "CurrentAccount" ("IsActive");

-- Create Transaction table
CREATE TABLE IF NOT EXISTS "Transaction" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Transaction" PRIMARY KEY AUTOINCREMENT,
    "AccountId" TEXT NOT NULL,
    "Type" TEXT NOT NULL,
    "Amount" TEXT NOT NULL,
    "TransactionDate" TEXT NOT NULL,
    "RequestId" TEXT NOT NULL,
    "Description" TEXT NULL,
    CONSTRAINT "FK_Transaction_CurrentAccount_AccountId" FOREIGN KEY ("AccountId") REFERENCES "CurrentAccount" ("AccountId") ON DELETE CASCADE
);

-- Create indexes for Transaction
CREATE INDEX IF NOT EXISTS "IX_Transaction_AccountId" ON "Transaction" ("AccountId");
CREATE INDEX IF NOT EXISTS "IX_Transaction_TransactionDate" ON "Transaction" ("TransactionDate");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Transaction_RequestId" ON "Transaction" ("RequestId");
