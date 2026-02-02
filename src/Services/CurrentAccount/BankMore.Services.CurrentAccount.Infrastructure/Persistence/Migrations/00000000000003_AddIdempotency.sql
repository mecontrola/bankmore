-- Migration: AddIdempotency
-- Description: Creates the Idempotency table for caching responses to write operations
-- Date: 2024-01-01
-- Requirements: 7.1, 6.3

-- Create Idempotency table
CREATE TABLE IF NOT EXISTS "Idempotency" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Idempotency" PRIMARY KEY,
    "ResponseBody" TEXT NOT NULL,
    "StatusCode" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "ExpiresAt" TEXT NOT NULL
);

-- Create indexes for Idempotency
CREATE INDEX IF NOT EXISTS "IX_Idempotency_CreatedAt" ON "Idempotency" ("CreatedAt");
CREATE INDEX IF NOT EXISTS "IX_Idempotency_ExpiresAt" ON "Idempotency" ("ExpiresAt");
