using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace digioz.Portal.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGameListingTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GameGenre",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameGenre", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Platform",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Platform", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Game",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ReleaseDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CoverImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Approved = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    LicenseType = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Game", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Game_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "GameGenreMap",
                columns: table => new
                {
                    GameId = table.Column<int>(type: "int", nullable: false),
                    GameGenreId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameGenreMap", x => new { x.GameId, x.GameGenreId });
                    table.ForeignKey(
                        name: "FK_GameGenreMap_Game_GameId",
                        column: x => x.GameId,
                        principalTable: "Game",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GameGenreMap_GameGenre_GameGenreId",
                        column: x => x.GameGenreId,
                        principalTable: "GameGenre",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GamePlatform",
                columns: table => new
                {
                    GameId = table.Column<int>(type: "int", nullable: false),
                    PlatformId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GamePlatform", x => new { x.GameId, x.PlatformId });
                    table.ForeignKey(
                        name: "FK_GamePlatform_Game_GameId",
                        column: x => x.GameId,
                        principalTable: "Game",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GamePlatform_Platform_PlatformId",
                        column: x => x.PlatformId,
                        principalTable: "Platform",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GameLink",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GameId = table.Column<int>(type: "int", nullable: false),
                    LinkType = table.Column<int>(type: "int", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Url = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameLink", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GameLink_Game_GameId",
                        column: x => x.GameId,
                        principalTable: "Game",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GameImage",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GameId = table.Column<int>(type: "int", nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameImage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GameImage_Game_GameId",
                        column: x => x.GameId,
                        principalTable: "Game",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Review",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GameId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Review", x => x.Id);
                    table.CheckConstraint("CK_Review_Rating", "[Rating] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_Review_Game_GameId",
                        column: x => x.GameId,
                        principalTable: "Game",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Review_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(name: "UQ_GameGenre_Name", table: "GameGenre", column: "Name", unique: true);
            migrationBuilder.CreateIndex(name: "UQ_Platform_Name", table: "Platform", column: "Name", unique: true);
            migrationBuilder.CreateIndex(name: "IX_Game_Title", table: "Game", column: "Title");
            migrationBuilder.CreateIndex(name: "IX_Game_UserId", table: "Game", column: "UserId");
            migrationBuilder.CreateIndex(name: "IX_GameGenreMap_GameGenreId", table: "GameGenreMap", column: "GameGenreId");
            migrationBuilder.CreateIndex(name: "IX_GamePlatform_PlatformId", table: "GamePlatform", column: "PlatformId");
            migrationBuilder.CreateIndex(name: "IX_GameLink_GameId", table: "GameLink", column: "GameId");
            migrationBuilder.CreateIndex(name: "IX_GameImage_GameId", table: "GameImage", column: "GameId");
            migrationBuilder.CreateIndex(name: "UQ_Review_GameId_UserId", table: "Review", columns: new[] { "GameId", "UserId" }, unique: true);
            migrationBuilder.CreateIndex(name: "IX_Review_UserId", table: "Review", column: "UserId");

            SeedData(migrationBuilder);
        }

        private static void SeedData(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
INSERT INTO GameGenre (Name) VALUES
(N'Action'), (N'Adventure'), (N'Platformer'), (N'Puzzle'), (N'Racing'),
(N'Role-Playing'), (N'Shooter'), (N'Simulation'), (N'Sports'), (N'Strategy');

INSERT INTO Platform (Name) VALUES
(N'PC'), (N'PlayStation 4'), (N'PlayStation 5'), (N'Xbox One'), (N'Xbox Series X|S'),
(N'Nintendo Switch'), (N'Mobile');
");

            migrationBuilder.Sql(@"
DECLARE @adminUserId nvarchar(450) = (SELECT TOP 1 Id FROM AspNetUsers WHERE UserName = 'admin@domain.com');

INSERT INTO Game (Title, Description, ReleaseDate, UserId) VALUES
(N'The Legend of Zelda: Breath of the Wild', N'An open-world adventure where Link awakens after a long sleep and explores a vast, ruined Hyrule.', '2017-03-03', @adminUserId),
(N'Stardew Valley', N'Restore your grandfather''s old farm, grow crops, raise animals and get to know the people of Pelican Town.', '2016-02-26', @adminUserId),
(N'Portal 2', N'A first-person puzzle game built around a device that creates linked portals, with single-player and co-op campaigns.', '2011-04-19', @adminUserId),
(N'Sid Meier''s Civilization VI', N'A turn-based strategy game in which you guide a civilization from the ancient era into the information age.', '2016-10-21', @adminUserId),
(N'Hades', N'A rogue-like dungeon crawler where the prince of the Underworld fights to escape the realm of the dead.', '2020-09-17', @adminUserId);

-- LicenseType 2 = Paid / Commercial
UPDATE Game SET Approved = 1, LicenseType = 2;

INSERT INTO GameGenreMap (GameId, GameGenreId)
SELECT g.Id, ge.Id FROM (VALUES
    (N'The Legend of Zelda: Breath of the Wild', N'Action'),
    (N'The Legend of Zelda: Breath of the Wild', N'Adventure'),
    (N'Stardew Valley', N'Role-Playing'),
    (N'Stardew Valley', N'Simulation'),
    (N'Portal 2', N'Platformer'),
    (N'Portal 2', N'Puzzle'),
    (N'Sid Meier''s Civilization VI', N'Strategy'),
    (N'Hades', N'Action'),
    (N'Hades', N'Role-Playing')
) AS s(Title, GenreName)
INNER JOIN Game g ON g.Title = s.Title
INNER JOIN GameGenre ge ON ge.Name = s.GenreName;

INSERT INTO GamePlatform (GameId, PlatformId)
SELECT g.Id, p.Id FROM (VALUES
    (N'The Legend of Zelda: Breath of the Wild', N'Nintendo Switch'),
    (N'Stardew Valley', N'PC'),
    (N'Stardew Valley', N'PlayStation 4'),
    (N'Stardew Valley', N'Xbox One'),
    (N'Stardew Valley', N'Nintendo Switch'),
    (N'Stardew Valley', N'Mobile'),
    (N'Portal 2', N'PC'),
    (N'Sid Meier''s Civilization VI', N'PC'),
    (N'Sid Meier''s Civilization VI', N'PlayStation 4'),
    (N'Sid Meier''s Civilization VI', N'Xbox One'),
    (N'Sid Meier''s Civilization VI', N'Nintendo Switch'),
    (N'Sid Meier''s Civilization VI', N'Mobile'),
    (N'Hades', N'PC'),
    (N'Hades', N'Nintendo Switch')
) AS s(Title, PlatformName)
INNER JOIN Game g ON g.Title = s.Title
INNER JOIN Platform p ON p.Name = s.PlatformName;
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM Menu WHERE Location = 'LeftMenu' AND Controller = 'Games')
BEGIN
    DECLARE @adminUserId nvarchar(450) = (SELECT TOP 1 Id FROM AspNetUsers WHERE UserName = 'admin@domain.com');
    DECLARE @sortOrder int = (SELECT ISNULL(MAX(SortOrder), 0) + 1 FROM Menu WHERE Location = 'LeftMenu');

    INSERT INTO Menu (UserId, Name, Location, Controller, Action, Url, Target, Visible, SortOrder, Timestamp)
    VALUES (@adminUserId, 'Games', 'LeftMenu', 'Games', 'Index', NULL, NULL, 1, @sortOrder, GETDATE());
END
");

            // Disabled by default: an administrator enables it under Admin > Plugins.
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM Plugin WHERE Name = 'Games')
BEGIN
    INSERT INTO Plugin (Name, Dll, IsEnabled) VALUES (N'Games', NULL, 0);
END
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM Menu WHERE Location = 'LeftMenu' AND Controller = 'Games';");
            migrationBuilder.Sql("DELETE FROM Plugin WHERE Name = 'Games';");

            migrationBuilder.DropTable(name: "Review");
            migrationBuilder.DropTable(name: "GameImage");
            migrationBuilder.DropTable(name: "GameLink");
            migrationBuilder.DropTable(name: "GamePlatform");
            migrationBuilder.DropTable(name: "GameGenreMap");
            migrationBuilder.DropTable(name: "Game");
            migrationBuilder.DropTable(name: "Platform");
            migrationBuilder.DropTable(name: "GameGenre");
        }
    }
}
