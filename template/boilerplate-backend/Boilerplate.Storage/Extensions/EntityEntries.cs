using System.Linq;
using Boilerplate.Middleware.Base.Entity;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Boilerplate.Storage.Extensions
{
    internal static class EntityEntries
    {
        public static bool IsSoftDeleted(this EntityEntry entry)
        {
            var isDeletedProperty = entry.Properties.FirstOrDefault(property => property.Metadata.Name == nameof(IDeletionAuditedEntity.IsDeleted));
            return isDeletedProperty is { IsModified: true, OriginalValue: false, CurrentValue: true };
        }
    }
}