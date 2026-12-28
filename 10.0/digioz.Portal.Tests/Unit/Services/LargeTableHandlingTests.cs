using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using digioz.Portal.Bo;
using digioz.Portal.Dal;
using digioz.Portal.Dal.Services;
using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Web.Services;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace digioz.Portal.Tests.Unit.Services
{
    [TestFixture]
    public class LargeTableHandlingTests
    {
        // SQLite is used because the InMemory provider does not support ExecuteDelete
        private SqliteConnection _connection = null!;
        private digiozPortalContext _context = null!;

        [SetUp]
        public void SetUp()
        {
            _connection = new SqliteConnection("DataSource=:memory:;Foreign Keys=False");
            _connection.Open();
            _context = new digiozPortalContext(new DbContextOptionsBuilder<digiozPortalContext>()
                .UseSqlite(_connection)
                .Options);

            // Only the tables under test; the full model uses SQL Server specific column types
            _context.Database.ExecuteSqlRaw(@"
                CREATE TABLE ""Log"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""Message"" TEXT, ""Level"" TEXT,
                    ""Timestamp"" TEXT, ""Exception"" TEXT, ""LogEvent"" TEXT);
                CREATE TABLE ""VisitorInfo"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT,
                    ""Timestamp"" TEXT, ""Host"" TEXT, ""HostName"" TEXT, ""Href"" TEXT, ""IpAddress"" TEXT,
                    ""Platform"" TEXT, ""Referrer"" TEXT, ""SessionId"" TEXT,
                    ""UserAgent"" TEXT, ""UserLanguage"" TEXT);
                CREATE TABLE ""VisitorSession"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""IpAddress"" TEXT,
                    ""PageUrl"" TEXT, ""SessionId"" TEXT, ""Username"" TEXT, ""DateCreated"" TEXT, ""DateModified"" TEXT);");
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        private static VisitorSession Session(string sessionId, DateTime at, string page = "/") => new()
        {
            SessionId = sessionId,
            PageUrl = page,
            IpAddress = "127.0.0.1",
            DateCreated = at,
            DateModified = at
        };

        [Test]
        public void UpsertRange_InsertsOneRowPerSession_AndUpdatesExistingRows()
        {
            var service = new VisitorSessionService(_context);
            var start = new DateTime(2025, 1, 1, 10, 0, 0);

            service.UpsertRange(new[] { Session("a", start, "/1"), Session("a", start.AddMinutes(1), "/2") });
            service.UpsertRange(new[] { Session("a", start.AddMinutes(5), "/3"), Session("b", start) });

            var rows = _context.VisitorSessions.AsNoTracking().OrderBy(v => v.SessionId).ToList();
            rows.Should().HaveCount(2);
            rows[0].PageUrl.Should().Be("/3");
            rows[0].DateCreated.Should().Be(start);
            rows[0].DateModified.Should().Be(start.AddMinutes(5));
        }

        [Test]
        public async Task DeleteByDateRangeAsync_DeletesAllMatchingRows_AcrossBatches()
        {
            var cutoff = new DateTime(2025, 1, 10);
            for (var i = 0; i < 7; i++)
                _context.Logs.Add(new Log { Message = "old", Timestamp = cutoff.AddDays(-1) });
            _context.Logs.Add(new Log { Message = "new", Timestamp = cutoff.AddDays(1) });
            _context.Logs.Add(new Log { Message = "undated" });
            _context.SaveChanges();

            var removed = await new LogService(_context).DeleteByDateRangeAsync(null, cutoff, batchSize: 3);

            removed.Should().Be(7);
            _context.Logs.Select(l => l.Message).ToList().Should().BeEquivalentTo("new", "undated");
        }

        [Test]
        public async Task DeleteByDateRangeAsync_WithoutDates_Throws()
        {
            var act = () => new VisitorInfoService(_context).DeleteByDateRangeAsync(null, null);

            await act.Should().ThrowAsync<ArgumentException>();
        }

        [Test]
        public void Search_WithSince_IgnoresOlderRows()
        {
            var service = new LogService(_context);
            service.AddRange(new[]
            {
                new Log { Message = "boom old", Timestamp = DateTime.UtcNow.AddDays(-60) },
                new Log { Message = "boom new", Timestamp = DateTime.UtcNow }
            });
            var since = DateTime.UtcNow.AddDays(-30);

            service.CountSearch("boom", since).Should().Be(1);
            service.SearchPaged("boom", 1, 10, since).Single().Message.Should().Be("boom new");
            service.CountSearch("boom").Should().Be(2);
        }

        [Test]
        public async Task DataRetention_RemovesOnlyExpiredRows_AndKeepsTablesSetToZero()
        {
            _context.VisitorSessions.AddRange(Session("old", DateTime.Now.AddDays(-9)), Session("new", DateTime.Now.AddDays(-7)));
            _context.VisitorInfos.AddRange(
                new VisitorInfo { SessionId = "old", Timestamp = DateTime.UtcNow.AddDays(-92) },
                new VisitorInfo { SessionId = "new", Timestamp = DateTime.UtcNow });
            _context.Logs.Add(new Log { Message = "ancient", Timestamp = DateTime.UtcNow.AddYears(-5) });
            _context.SaveChanges();

            using var provider = new ServiceCollection()
                .AddSingleton(_context)
                .AddScoped<IVisitorSessionService, VisitorSessionService>()
                .AddScoped<IVisitorInfoService, VisitorInfoService>()
                .AddScoped<ILogService, LogService>()
                .BuildServiceProvider();
            var retention = new DataRetentionService(
                provider.GetRequiredService<IServiceScopeFactory>(),
                Options.Create(new DataRetentionOptions { Enabled = true, LogDays = 0 }),
                NullLogger<DataRetentionService>.Instance);

            await retention.CleanupAsync(CancellationToken.None);

            _context.VisitorSessions.Select(v => v.SessionId).ToList().Should().Equal("new");
            _context.VisitorInfos.Select(v => v.SessionId).ToList().Should().Equal("new");
            _context.Logs.Count().Should().Be(1);
        }
    }
}
