-- Migration: InitialCreate
-- Description: Creates the initial database schema for Transfer table
-- Date: 2024-01-01
-- Requirements: 1.5

-- Create Transfer table
CREATE TABLE IF NOT EXISTS Transfer (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TransferId TEXT NOT NULL UNIQUE,
    SourceAccountId TEXT NOT NULL,
    SourceAccountNumber TEXT NOT NULL,
    DestinationAccountNumber TEXT NOT NULL,
    Amount REAL NOT NULL CHECK(Amount > 0),
    Fee REAL NOT NULL CHECK(Fee >= 0),
    TotalAmount REAL NOT NULL CHECK(TotalAmount > 0),
    Status TEXT NOT NULL DEFAULT 'Completed',
    TransferDate TEXT NOT NULL DEFAULT (datetime('now')),
    RequestId TEXT NOT NULL UNIQUE,
    Description TEXT NULL
);

-- Create indexes for Transfer table
CREATE INDEX IF NOT EXISTS idx_transfer_transferid ON Transfer(TransferId);
CREATE INDEX IF NOT EXISTS idx_transfer_sourceaccountid ON Transfer(SourceAccountId);
CREATE INDEX IF NOT EXISTS idx_transfer_requestid ON Transfer(RequestId);
CREATE INDEX IF NOT EXISTS idx_transfer_date ON Transfer(TransferDate);
CREATE INDEX IF NOT EXISTS idx_transfer_status ON Transfer(Status);
