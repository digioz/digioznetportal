using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using digioz.Portal.Bo;

namespace digioz.Portal.Dal.Services.Interfaces
{
    public interface IVisitorInfoService
    {
        VisitorInfo Get(long id);
        List<VisitorInfo> GetAll();
        List<VisitorInfo> GetAllGreaterThan(DateTime timestamp);
        List<VisitorInfo> GetLastN(int n, string sortOrder);
        void Add(VisitorInfo info);
        void AddRange(IEnumerable<VisitorInfo> infos);
        void Update(VisitorInfo info);
        void Delete(long id);
        // New: pagination and search helpers for Admin/Visitor
        List<VisitorInfo> GetPaged(int page, int pageSize);
        List<VisitorInfo> SearchPaged(string term, int page, int pageSize, DateTime? since = null);
        int CountAll();
        int CountSearch(string term, DateTime? since = null);

        /// <summary>Distinct IP address and user agent pairs seen since the given UTC time.</summary>
        List<VisitorInfo> GetDistinctAgentsSince(DateTime timestamp);

        // Set-based operations for large date ranges
        bool AnyInDateRange(DateTime? start, DateTime? end);
        IAsyncEnumerable<VisitorInfo> StreamByDateRange(DateTime? start, DateTime? end);
        Task<int> DeleteByDateRangeAsync(DateTime? start, DateTime? end, int batchSize = BatchDeleteExtensions.DefaultBatchSize, CancellationToken cancellationToken = default);
        Dictionary<DateTime, int> GetUniqueVisitorCountsByDate(DateTime startDate, DateTime endDate);

        // New: filtered retrieval for bulk export/purge operations
        List<VisitorInfo> GetByDateRange(DateTime? start, DateTime? end);

        // New: bulk delete for performance
        int DeleteRange(IEnumerable<long> ids);
    }
}
