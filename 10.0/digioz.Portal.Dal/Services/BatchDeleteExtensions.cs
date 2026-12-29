using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace digioz.Portal.Dal.Services
{
    public static class BatchDeleteExtensions
    {
        // Stays below SQL Server's lock escalation threshold so inserts are not blocked by a table lock.
        public const int DefaultBatchSize = 4000;

        /// <summary>Deletes all matching rows without loading them, one short statement per batch.</summary>
        public static async Task<int> DeleteInBatchesAsync<T>(this IOrderedQueryable<T> query, int batchSize, CancellationToken cancellationToken)
        {
            if (batchSize < 1) batchSize = DefaultBatchSize;

            var total = 0;
            int deleted;
            do
            {
                deleted = await query.Take(batchSize).ExecuteDeleteAsync(cancellationToken);
                total += deleted;
            } while (deleted == batchSize);

            return total;
        }
    }
}
