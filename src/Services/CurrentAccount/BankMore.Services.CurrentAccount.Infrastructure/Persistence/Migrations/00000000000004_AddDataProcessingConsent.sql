-- Migration: AddDataProcessingConsent
-- Description: Creates the DataProcessingConsent table for LGPD compliance
-- Date: 2024-01-01
-- Requirements: 7.1, 12.1

-- Create DataProcessingConsent table
CREATE TABLE IF NOT EXISTS "DataProcessingConsent" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_DataProcessingConsent" PRIMARY KEY AUTOINCREMENT,
    "AccountId" TEXT NOT NULL,
    "LegalBasis" TEXT NOT NULL,
    "Purpose" TEXT NOT NULL,
    "ConsentDate" TEXT NOT NULL,
    "RevokedDate" TEXT NULL,
    "IsActive" INTEGER NOT NULL,
    "ConsentText" TEXT NULL,
    "IpAddress" TEXT NOT NULL
);

-- Create indexes for DataProcessingConsent
CREATE INDEX IF NOT EXISTS "IX_DataProcessingConsent_AccountId" ON "DataProcessingConsent" ("AccountId");
CREATE INDEX IF NOT EXISTS "IX_DataProcessingConsent_ConsentDate" ON "DataProcessingConsent" ("ConsentDate");
CREATE INDEX IF NOT EXISTS "IX_DataProcessingConsent_IsActive" ON "DataProcessingConsent" ("IsActive");
CREATE INDEX IF NOT EXISTS "IX_DataProcessingConsent_AccountId_IsActive" ON "DataProcessingConsent" ("AccountId", "IsActive");
