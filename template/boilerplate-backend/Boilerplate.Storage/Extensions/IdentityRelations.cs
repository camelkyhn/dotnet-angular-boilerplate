using System.Linq;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Boilerplate.Storage.Extensions
{
    public static class IdentityRelations
    {
        public static void AddAuditedUserRelations(this ModelBuilder builder)
        {
            foreach (var entityType in builder.Model.GetEntityTypes().ToList())
            {
                if (typeof(ICreationAuditedEntity).IsAssignableFrom(entityType.ClrType))
                {
                    AddAuditedUserRelation(builder, entityType, nameof(ICreationAuditedEntity.CreatorUser), nameof(ICreationAuditedEntity.CreatorUserId));
                }

                if (typeof(IModificationAuditedEntity).IsAssignableFrom(entityType.ClrType))
                {
                    AddAuditedUserRelation(builder, entityType, nameof(IModificationAuditedEntity.LastModifierUser), nameof(IModificationAuditedEntity.LastModifierUserId));
                }

                if (typeof(IDeletionAuditedEntity).IsAssignableFrom(entityType.ClrType))
                {
                    AddAuditedUserRelation(builder, entityType, nameof(IDeletionAuditedEntity.DeleterUser), nameof(IDeletionAuditedEntity.DeleterUserId));
                }
            }
        }

        private static void AddAuditedUserRelation(ModelBuilder builder, IMutableEntityType entityType, string navigationName, string foreignKeyName)
        {
            builder.Entity(entityType.ClrType)
                .HasOne(typeof(User), navigationName)
                .WithMany()
                .HasForeignKey(foreignKeyName)
                .IsRequired(false);
        }
    }
}
