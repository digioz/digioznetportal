using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using digioz.Portal.Bo;
using digioz.Portal.Dal.Services.Interfaces;

namespace digioz.Portal.Dal.Services
{
    public class VisitorSessionService : IVisitorSessionService
    {
        private readonly digiozPortalContext _context;

        public VisitorSessionService(digiozPortalContext context)
        {
            _context = context;
        }

        public VisitorSession Get(int id)
        {
            return _context.VisitorSessions.Include(x => x.Profile).FirstOrDefault(x => x.Id == id);
        }

        public List<VisitorSession> GetAll()
        {
            return _context.VisitorSessions.Include(x => x.Profile).ToList();
        }

        public List<VisitorSession> GetAllGreaterThan(DateTime dateTime)
        {
            return _context.VisitorSessions
                .Include(x => x.Profile)
                .Where(x => x.DateModified >= dateTime)
                .ToList();
        }

        public int CountActiveSince(DateTime dateTime)
            => _context.VisitorSessions.Count(x => x.DateModified >= dateTime);

        public List<string> GetActiveUsernamesSince(DateTime dateTime)
            => _context.VisitorSessions
                .Where(x => x.DateModified >= dateTime && x.Username != null)
                .Select(x => x.Username)
                .Distinct()
                .ToList();

        public void UpsertRange(IEnumerable<VisitorSession> sessions)
        {
            // Collapse repeated hits so each session is written once: latest values, earliest creation
            var hits = sessions
                .Where(s => !string.IsNullOrEmpty(s.SessionId))
                .GroupBy(s => s.SessionId)
                .Select(g =>
                {
                    var latest = g.Last();
                    latest.DateCreated = g.First().DateCreated;
                    return latest;
                })
                .ToList();
            if (hits.Count == 0) return;

            var ids = hits.Select(s => s.SessionId).ToList();
            var existing = _context.VisitorSessions
                .Where(v => ids.Contains(v.SessionId))
                .ToList()
                .GroupBy(v => v.SessionId)
                .ToDictionary(g => g.Key, g => g.First());

            foreach (var hit in hits)
            {
                if (existing.TryGetValue(hit.SessionId, out var row))
                {
                    row.PageUrl = hit.PageUrl;
                    row.Username = hit.Username;
                    row.IpAddress = hit.IpAddress;
                    row.DateModified = hit.DateModified;
                }
                else
                {
                    _context.VisitorSessions.Add(hit);
                }
            }

            _context.SaveChanges();
        }

        #nullable enable
        public VisitorSession? GetBySessionId(string sessionId)
        {
            return _context.VisitorSessions.FirstOrDefault(x => x.SessionId == sessionId);
        }
#nullable restore

        public int CountAll() => _context.VisitorSessions.Count();

        public int CountSearch(string term, DateTime? since = null)
        {
            if (string.IsNullOrWhiteSpace(term)) return CountAll();
            return Matching(term, since).Count();
        }

        // LIKE '%term%' cannot use an index, so 'since' limits how many rows have to be examined
        private IQueryable<VisitorSession> Matching(string term, DateTime? since)
        {
            var like = $"%{term.Trim()}%";
            var query = _context.VisitorSessions.AsQueryable();
            if (since.HasValue)
                query = query.Where(v => v.DateModified >= since.Value);
            return query.Where(v => EF.Functions.Like(v.SessionId, like)
                         || EF.Functions.Like(v.PageUrl, like)
                         || EF.Functions.Like(v.Username, like)
                         || EF.Functions.Like(v.IpAddress, like));
        }

        public List<VisitorSession> GetPaged(int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            var skip = (page - 1) * pageSize;
            return _context.VisitorSessions
                .Include(x => x.Profile)
                .OrderByDescending(v => v.DateModified)
                .ThenByDescending(v => v.Id)
                .Skip(skip)
                .Take(pageSize)
                .AsNoTracking()
                .ToList();
        }

        public List<VisitorSession> SearchPaged(string term, int page, int pageSize, DateTime? since = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            var skip = (page - 1) * pageSize;
            if (string.IsNullOrWhiteSpace(term)) return GetPaged(page, pageSize);
            return Matching(term, since)
                .Include(x => x.Profile)
                .OrderByDescending(v => v.DateModified)
                .ThenByDescending(v => v.Id)
                .Skip(skip)
                .Take(pageSize)
                .AsNoTracking()
                .ToList();
        }

        public void Add(VisitorSession session)
        {
            _context.VisitorSessions.Add(session);
            _context.SaveChanges();
        }

        public void Update(VisitorSession session)
        {
            _context.VisitorSessions.Update(session);
            _context.SaveChanges();
        }

        public void Delete(int id)
        {
            var session = _context.VisitorSessions.Find(id);
            if (session != null)
            {
                _context.VisitorSessions.Remove(session);
                _context.SaveChanges();
            }
        }

        // New: filtered retrieval for bulk export/purge operations
        public List<VisitorSession> GetByDateRange(DateTime? start, DateTime? end)
            => InDateRange(start, end).OrderBy(v => v.DateModified).ThenBy(v => v.Id).AsNoTracking().ToList();

        public bool AnyInDateRange(DateTime? start, DateTime? end) => InDateRange(start, end).Any();

        public IAsyncEnumerable<VisitorSession> StreamByDateRange(DateTime? start, DateTime? end)
            => InDateRange(start, end).OrderBy(v => v.DateModified).ThenBy(v => v.Id).AsNoTracking().AsAsyncEnumerable();

        public Task<int> DeleteByDateRangeAsync(DateTime? start, DateTime? end,
            int batchSize = BatchDeleteExtensions.DefaultBatchSize, CancellationToken cancellationToken = default)
        {
            if (start == null && end == null)
                throw new ArgumentException("A start or end date is required.");
            return InDateRange(start, end).OrderBy(v => v.DateModified).DeleteInBatchesAsync(batchSize, cancellationToken);
        }

        private IQueryable<VisitorSession> InDateRange(DateTime? start, DateTime? end)
        {
            var query = _context.VisitorSessions.AsQueryable();

            // Only consider records that have a DateModified
            query = query.Where(v => v.DateModified != default);

            if (start.HasValue)
            {
                var s = start.Value.Date;
                query = query.Where(v => v.DateModified >= s);
            }

            if (end.HasValue)
            {
                var e = end.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(v => v.DateModified <= e);
            }

            return query;
        }

        // New: bulk delete for performance
        public int DeleteRange(IEnumerable<int> ids)
        {
            if (ids == null || !ids.Any()) return 0;

            var idList = ids.ToHashSet();
            var records = _context.VisitorSessions.Where(v => idList.Contains(v.Id)).ToList();
            
            if (records.Count == 0) return 0;

            _context.VisitorSessions.RemoveRange(records);
            _context.SaveChanges();
            
            return records.Count;
        }
    }
}
