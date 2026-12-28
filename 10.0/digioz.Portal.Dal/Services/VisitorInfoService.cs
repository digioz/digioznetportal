using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using digioz.Portal.Bo;
using digioz.Portal.Dal.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace digioz.Portal.Dal.Services
{
    public class VisitorInfoService : IVisitorInfoService
    {
        private readonly digiozPortalContext _context;

        public VisitorInfoService(digiozPortalContext context)
        {
            _context = context;
        }

        public VisitorInfo Get(long id)
        {
            return _context.VisitorInfos.Find(id);
        }

        public List<VisitorInfo> GetAll()
        {
            return _context.VisitorInfos.ToList();
        }

        public List<VisitorInfo> GetAllGreaterThan(DateTime timestamp)
        {
            return _context.VisitorInfos
                .Where(v => v.Timestamp.HasValue && v.Timestamp.Value >= timestamp)
                .AsNoTracking()
                .ToList();
        }

        public List<VisitorInfo> GetDistinctAgentsSince(DateTime timestamp)
        {
            return _context.VisitorInfos
                .Where(v => v.Timestamp >= timestamp && v.UserAgent != null)
                .Select(v => new { v.IpAddress, v.UserAgent })
                .Distinct()
                .AsEnumerable()
                .Select(v => new VisitorInfo { IpAddress = v.IpAddress, UserAgent = v.UserAgent })
                .ToList();
        }

        public List<VisitorInfo> GetLastN(int n, string sortOrder)
        {
            var query = _context.VisitorInfos.AsQueryable();
            if (sortOrder.ToLower() == "asc")
            {
                query = query.OrderBy(v => v.Timestamp).ThenBy(v => v.Id);
            }
            else
            {
                query = query.OrderByDescending(v => v.Timestamp).ThenByDescending(v => v.Id);
            }
            return query.Take(n).AsNoTracking().ToList();
        }

        public int CountAll() => _context.VisitorInfos.Count();

        public int CountSearch(string term, DateTime? since = null)
        {
            if (string.IsNullOrWhiteSpace(term)) return CountAll();
            return Matching(term, since).Count();
        }

        // LIKE '%term%' cannot use an index, so 'since' limits how many rows have to be examined
        private IQueryable<VisitorInfo> Matching(string term, DateTime? since)
        {
            var like = $"%{term.Trim()}%";
            var query = _context.VisitorInfos.AsQueryable();
            if (since.HasValue)
                query = query.Where(v => v.Timestamp >= since.Value);
            return query.Where(v => EF.Functions.Like(v.UserAgent, like)
                       || EF.Functions.Like(v.Href, like)
                       || EF.Functions.Like(v.Referrer, like)
                       || EF.Functions.Like(v.IpAddress, like));
        }

        public List<VisitorInfo> GetPaged(int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            var skip = (page - 1) * pageSize;
            return _context.VisitorInfos
                .OrderByDescending(v => v.Timestamp)
                .ThenByDescending(v => v.Id)
                .Skip(skip)
                .Take(pageSize)
                .AsNoTracking()
                .ToList();
        }

        public List<VisitorInfo> SearchPaged(string term, int page, int pageSize, DateTime? since = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            var skip = (page - 1) * pageSize;
            if (string.IsNullOrWhiteSpace(term)) return GetPaged(page, pageSize);
            return Matching(term, since)
                .OrderByDescending(v => v.Timestamp)
                .ThenByDescending(v => v.Id)
                .Skip(skip)
                .Take(pageSize)
                .AsNoTracking()
                .ToList();
        }

        public Dictionary<DateTime, int> GetUniqueVisitorCountsByDate(DateTime startDate, DateTime endDate)
        {
            // Ensure we're comparing dates only (no time component)
            var start = startDate.Date;
            var endExclusive = endDate.Date.AddDays(1);

            // Query database to get unique session counts per date.
            // Range predicates on the raw column allow an index seek.
            var result = _context.VisitorInfos
                .Where(v => v.Timestamp >= start &&
                            v.Timestamp < endExclusive &&
                            !string.IsNullOrEmpty(v.SessionId))
              .GroupBy(v => v.Timestamp.Value.Date)
            .Select(g => new
            {
                Date = g.Key,
                UniqueVisitors = g.Select(v => v.SessionId).Distinct().Count()
            })
                .AsNoTracking()
                      .ToDictionary(x => x.Date, x => x.UniqueVisitors);

            return result;
        }

        public void Add(VisitorInfo info)
        {
            _context.VisitorInfos.Add(info);
            _context.SaveChanges();
        }

        public void AddRange(IEnumerable<VisitorInfo> infos)
        {
            var list = infos is IList<VisitorInfo> l ? l : infos.ToList();
            if (list.Count == 0) return;
            _context.VisitorInfos.AddRange(list);
            _context.SaveChanges();
        }

        public void Update(VisitorInfo info)
        {
            _context.VisitorInfos.Update(info);
            _context.SaveChanges();
        }

        public void Delete(long id)
        {
            var info = _context.VisitorInfos.Find(id);
            if (info != null)
            {
                _context.VisitorInfos.Remove(info);
                _context.SaveChanges();
            }
        }

        // New: filtered retrieval for bulk export/purge operations
        public List<VisitorInfo> GetByDateRange(DateTime? start, DateTime? end)
            => InDateRange(start, end).OrderBy(v => v.Timestamp).ThenBy(v => v.Id).AsNoTracking().ToList();

        public bool AnyInDateRange(DateTime? start, DateTime? end) => InDateRange(start, end).Any();

        public IAsyncEnumerable<VisitorInfo> StreamByDateRange(DateTime? start, DateTime? end)
            => InDateRange(start, end).OrderBy(v => v.Timestamp).ThenBy(v => v.Id).AsNoTracking().AsAsyncEnumerable();

        public Task<int> DeleteByDateRangeAsync(DateTime? start, DateTime? end,
            int batchSize = BatchDeleteExtensions.DefaultBatchSize, CancellationToken cancellationToken = default)
        {
            if (start == null && end == null)
                throw new ArgumentException("A start or end date is required.");
            return InDateRange(start, end).OrderBy(v => v.Timestamp).DeleteInBatchesAsync(batchSize, cancellationToken);
        }

        private IQueryable<VisitorInfo> InDateRange(DateTime? start, DateTime? end)
        {
            var query = _context.VisitorInfos.AsQueryable();

            // Only consider records that have a timestamp
            query = query.Where(v => v.Timestamp.HasValue);

            if (start.HasValue)
            {
                var s = start.Value.Date;
                query = query.Where(v => v.Timestamp.Value >= s);
            }

            if (end.HasValue)
            {
                // normalize end to end of day
                var e = end.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(v => v.Timestamp.Value <= e);
            }

            return query;
        }

        // New: bulk delete for performance
        public int DeleteRange(IEnumerable<long> ids)
        {
            if (ids == null || !ids.Any()) return 0;

            var idList = ids.ToHashSet();
            var records = _context.VisitorInfos.Where(v => idList.Contains(v.Id)).ToList();
            
            if (records.Count == 0) return 0;

            _context.VisitorInfos.RemoveRange(records);
            _context.SaveChanges();
            
            return records.Count;
        }
    }
}
