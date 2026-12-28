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
    public class LogService : ILogService
    {
        private readonly digiozPortalContext _context;

        public LogService(digiozPortalContext context)
        {
            _context = context;
        }

        public Log Get(int id) => _context.Logs.Find(id);

        public List<Log> GetAll() => _context.Logs.ToList();

        public List<Log> GetLastN(int n, string order)
        {
            var query = _context.Logs.AsQueryable();
            query = order.ToLower() == "asc"
                ? query.OrderBy(l => l.Id)
                : query.OrderByDescending(l => l.Id);
            return query.Take(n).ToList();
        }

        public int CountAll() => _context.Logs.Count();

        public int CountSearch(string term, DateTime? since = null)
        {
            if (string.IsNullOrWhiteSpace(term)) return CountAll();
            return Matching(term, since).Count();
        }

        // LIKE '%term%' cannot use an index, so 'since' limits how many rows have to be examined
        private IQueryable<Log> Matching(string term, DateTime? since)
        {
            var like = $"%{term.Trim()}%";
            var query = _context.Logs.AsQueryable();
            if (since.HasValue)
                query = query.Where(l => l.Timestamp >= since.Value);
            return query.Where(l => EF.Functions.Like(l.Message, like)
                         || EF.Functions.Like(l.Level, like)
                         || EF.Functions.Like(l.LogEvent, like));
        }

        public List<Log> GetLatest(int count) => _context.Logs
            .OrderByDescending(l => l.Timestamp)
            .ThenByDescending(l => l.Id)
            .Take(count)
            .AsNoTracking()
            .ToList();

        public List<Log> Search(string term, int maxCount)
        {
            if (string.IsNullOrWhiteSpace(term)) return GetLatest(maxCount);
            return Matching(term, null)
                .OrderByDescending(l => l.Timestamp)
                .ThenByDescending(l => l.Id)
                .Take(maxCount)
                .AsNoTracking()
                .ToList();
        }

        public List<Log> GetPaged(int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            var skip = (page - 1) * pageSize;
            return _context.Logs
                .OrderByDescending(l => l.Timestamp)
                .ThenByDescending(l => l.Id)
                .Skip(skip)
                .Take(pageSize)
                .AsNoTracking()
                .ToList();
        }

        public List<Log> SearchPaged(string term, int page, int pageSize, DateTime? since = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            var skip = (page - 1) * pageSize;
            if (string.IsNullOrWhiteSpace(term)) return GetPaged(page, pageSize);
            return Matching(term, since)
                .OrderByDescending(l => l.Timestamp)
                .ThenByDescending(l => l.Id)
                .Skip(skip)
                .Take(pageSize)
                .AsNoTracking()
                .ToList();
        }

        public void Add(Log log)
        {
            _context.Logs.Add(log);
            _context.SaveChanges();
        }

        public void AddRange(IEnumerable<Log> logs)
        {
            var list = logs is IList<Log> l ? l : logs.ToList();
            if (list.Count == 0) return;
            _context.Logs.AddRange(list);
            _context.SaveChanges();
        }

        public void Update(Log log)
        {
            _context.Logs.Update(log);
            _context.SaveChanges();
        }

        public void Delete(int id)
        {
            var log = _context.Logs.Find(id);
            if (log != null)
            {
                _context.Logs.Remove(log);
                _context.SaveChanges();
            }
        }

        // New: filtered retrieval for bulk export/purge operations
        public List<Log> GetByDateRange(DateTime? start, DateTime? end)
            => InDateRange(start, end).OrderBy(l => l.Timestamp).ThenBy(l => l.Id).AsNoTracking().ToList();

        public bool AnyInDateRange(DateTime? start, DateTime? end) => InDateRange(start, end).Any();

        public IAsyncEnumerable<Log> StreamByDateRange(DateTime? start, DateTime? end)
            => InDateRange(start, end).OrderBy(l => l.Timestamp).ThenBy(l => l.Id).AsNoTracking().AsAsyncEnumerable();

        public Task<int> DeleteByDateRangeAsync(DateTime? start, DateTime? end,
            int batchSize = BatchDeleteExtensions.DefaultBatchSize, CancellationToken cancellationToken = default)
        {
            if (start == null && end == null)
                throw new ArgumentException("A start or end date is required.");
            return InDateRange(start, end).OrderBy(l => l.Timestamp).DeleteInBatchesAsync(batchSize, cancellationToken);
        }

        private IQueryable<Log> InDateRange(DateTime? start, DateTime? end)
        {
            var query = _context.Logs.AsQueryable();

            // Only consider records that have a timestamp
            query = query.Where(l => l.Timestamp.HasValue);

            if (start.HasValue)
            {
                var s = start.Value.Date;
                query = query.Where(l => l.Timestamp.Value >= s);
            }

            if (end.HasValue)
            {
                // normalize end to end of day
                var e = end.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(l => l.Timestamp.Value <= e);
            }

            return query;
        }

        // New: bulk delete for performance
        public int DeleteRange(IEnumerable<int> ids)
        {
            if (ids == null || !ids.Any()) return 0;

            var idList = ids.ToHashSet();
            var records = _context.Logs.Where(l => idList.Contains(l.Id)).ToList();
            
            if (records.Count == 0) return 0;

            _context.Logs.RemoveRange(records);
            _context.SaveChanges();
            
            return records.Count;
        }
    }
}
