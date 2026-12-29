-- Indexes for the VisitorSession, VisitorInfo and Log tables.
--
-- The application creates these automatically through the AddVisitorAndLogIndexes migration.
-- If the tables are already large, run this script manually before deploying so that
-- application startup does not have to wait for the index builds. It is safe to run repeatedly.
--
-- On Enterprise edition or Azure SQL, add WITH (ONLINE = ON) to avoid blocking writes.

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_VisitorSession_DateModified' AND object_id = OBJECT_ID(N'dbo.VisitorSession'))
	CREATE INDEX [IX_VisitorSession_DateModified] ON [dbo].[VisitorSession] ([DateModified] DESC, [Id] DESC);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_VisitorInfo_Timestamp' AND object_id = OBJECT_ID(N'dbo.VisitorInfo'))
	CREATE INDEX [IX_VisitorInfo_Timestamp] ON [dbo].[VisitorInfo] ([Timestamp] DESC, [Id] DESC) INCLUDE ([SessionId], [IpAddress]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Log_Timestamp' AND object_id = OBJECT_ID(N'dbo.Log'))
	CREATE INDEX [IX_Log_Timestamp] ON [dbo].[Log] ([Timestamp] DESC, [Id] DESC);
GO
