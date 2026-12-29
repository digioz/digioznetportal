using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace digioz.Portal.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVisitorAndLogIndexes : Migration
    {
        /// <inheritdoc />
        // These tables belong to digiozPortalContext, so the indexes are created with SQL.
        // Each statement is idempotent because large sites may run
        // Documentation/PerformanceIndexes.sql manually before deploying.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_VisitorSession_DateModified' AND object_id = OBJECT_ID(N'dbo.VisitorSession'))
    CREATE INDEX [IX_VisitorSession_DateModified] ON [dbo].[VisitorSession] ([DateModified] DESC, [Id] DESC);");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_VisitorInfo_Timestamp' AND object_id = OBJECT_ID(N'dbo.VisitorInfo'))
    CREATE INDEX [IX_VisitorInfo_Timestamp] ON [dbo].[VisitorInfo] ([Timestamp] DESC, [Id] DESC) INCLUDE ([SessionId], [IpAddress]);");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Log_Timestamp' AND object_id = OBJECT_ID(N'dbo.Log'))
    CREATE INDEX [IX_Log_Timestamp] ON [dbo].[Log] ([Timestamp] DESC, [Id] DESC);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS [IX_VisitorSession_DateModified] ON [dbo].[VisitorSession];");
            migrationBuilder.Sql("DROP INDEX IF EXISTS [IX_VisitorInfo_Timestamp] ON [dbo].[VisitorInfo];");
            migrationBuilder.Sql("DROP INDEX IF EXISTS [IX_Log_Timestamp] ON [dbo].[Log];");
        }
    }
}
