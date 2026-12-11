using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Storage.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Boilerplate.Storage.Interceptors
{
    public sealed class EntityAuditInterceptor : SaveChangesInterceptor
    {
        public static readonly EntityAuditInterceptor Instance = new();

        private EntityAuditInterceptor()
        {
        }

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            ApplyAuditFields(eventData.Context);
            return result;
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            ApplyAuditFields(eventData.Context);
            return ValueTask.FromResult(result);
        }

        private static void ApplyAuditFields(DbContext context)
        {
            if (context is not DatabaseContext databaseContext)
            {
                return;
            }

            databaseContext.ChangeTracker.DetectChanges();
            var now = databaseContext.SaveTime;
            var userId = databaseContext.CurrentUserId;
            foreach (var entry in databaseContext.ChangeTracker.Entries())
            {
                if (entry.State == EntityState.Added)
                {
                    if (entry.Entity is ICreationAuditedEntity createdEntity && createdEntity.CreationTime == default)
                    {
                        createdEntity.CreationTime = now;
                        createdEntity.CreatorUserId ??= userId;
                    }
                }
                else if (entry.State == EntityState.Modified)
                {
                    if (entry.Entity is IDeletionAuditedEntity deletedEntity && entry.IsSoftDeleted())
                    {
                        deletedEntity.DeletionTime = now;
                        deletedEntity.DeleterUserId = userId ?? deletedEntity.DeleterUserId;
                    }
                    else if (entry.Entity is IModificationAuditedEntity modifiedEntity)
                    {
                        modifiedEntity.LastModificationTime = now;
                        modifiedEntity.LastModifierUserId = userId ?? modifiedEntity.LastModifierUserId;
                    }
                }
            }
        }
    }
}