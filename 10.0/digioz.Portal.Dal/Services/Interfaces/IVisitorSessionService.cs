using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using digioz.Portal.Bo;

namespace digioz.Portal.Dal.Services.Interfaces
{
    public interface IVisitorSessionService
    {
        VisitorSession Get(int id);
        List<VisitorSession> GetAll();
        List<VisitorSession> GetAllGreaterThan(DateTime dateTime);
#nullable enable
        /// <summary>Returns the session with the given session id, or null when no session matches.</summary>
        VisitorSession? GetBySessionId(string sessionId);
#nullable restore
        void Add(VisitorSession session);
        void Update(VisitorSession session);
        void Delete(int id);
        List<VisitorSession> GetPaged(int page, int pageSize);
        List<VisitorSession> SearchPaged(string term, int page, int pageSize, DateTime? since = null);
        int CountAll();
        int CountSearch(string term, DateTime? since = null);

        int CountActiveSince(DateTime dateTime);
        List<string> GetActiveUsernamesSince(DateTime dateTime);
        /// <summary>Inserts or updates one row per session id from a batch of page hits, given in arrival order.</summary>
        void UpsertRange(IEnumerable<VisitorSession> sessions);

        // Set-based operations for large date ranges
        bool AnyInDateRange(DateTime? start, DateTime? end);
        IAsyncEnumerable<VisitorSession> StreamByDateRange(DateTime? start, DateTime? end);
        Task<int> DeleteByDateRangeAsync(DateTime? start, DateTime? end, int batchSize = BatchDeleteExtensions.DefaultBatchSize, CancellationToken cancellationToken = default);
        List<VisitorSession> GetByDateRange(DateTime? start, DateTime? end);
        int DeleteRange(IEnumerable<int> ids);
    }
}
