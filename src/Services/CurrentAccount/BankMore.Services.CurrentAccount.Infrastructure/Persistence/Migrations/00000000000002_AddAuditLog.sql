-- Migration: AddAuditLog
-- Description: Creates the AuditLog table for tracking all write operations
-- Date: 2024-01-01
-- Requirements: 7.1, 11.1, 11.2, 11.3

-- Create AuditLog table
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

-- Create indexes for AuditLog
CREATE INDEX IF NOT EXISTS "IX_AuditLog_Action" ON "AuditLog" ("Action");
CREATE INDEX IF NOT EXISTS "IX_AuditLog_EntityType" ON "AuditLog" ("EntityType");
CREATE INDEX IF NOT EXISTS "IX_AuditLog_EntityId" ON "AuditLog" ("EntityId");
CREATE INDEX IF NOT EXISTS "IX_AuditLog_EntityType_EntityId" ON "AuditLog" ("EntityType", "EntityId");
CREATE INDEX IF NOT EXISTS "IX_AuditLog_UserId" ON "AuditLog" ("UserId");
CREATE INDEX IF NOT EXISTS "IX_AuditLog_Timestamp" ON "AuditLog" ("Timestamp");
CREATE INDEX IF NOT EXISTS "IX_AuditLog_CorrelationId" ON "AuditLog" ("CorrelationId");
