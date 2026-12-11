using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Boilerplate.Storage.Interceptors
{
    public sealed class CommittedActionInterceptor : DbTransactionInterceptor
    {
        public static readonly CommittedActionInterceptor Instance = new();

        private CommittedActionInterceptor()
        {
        }

        public override DbTransaction TransactionStarted(DbConnection connection, TransactionEndEventData eventData, DbTransaction result)
        {
            (eventData.Context as DatabaseContext)?.ClearCommittedActions();
            return result;
        }

        public override ValueTask<DbTransaction> TransactionStartedAsync(DbConnection connection, TransactionEndEventData eventData, DbTransaction result, CancellationToken cancellationToken = default)
        {
            (eventData.Context as DatabaseContext)?.ClearCommittedActions();
            return ValueTask.FromResult(result);
        }

        public override void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData)
        {
            (eventData.Context as DatabaseContext)?.RunCommittedActionsAsync().GetAwaiter().GetResult();
        }

        public override async Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            if (eventData.Context is DatabaseContext context)
            {
                await context.RunCommittedActionsAsync();
            }
        }

        public override void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData)
        {
            (eventData.Context as DatabaseContext)?.ClearCommittedActions();
        }

        public override Task TransactionRolledBackAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            (eventData.Context as DatabaseContext)?.ClearCommittedActions();
            return Task.CompletedTask;
        }
    }
}