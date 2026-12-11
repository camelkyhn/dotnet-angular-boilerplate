using Boilerplate.Middleware.Entities.Identity;
using System;
using Boilerplate.Middleware.Attributes;

namespace Boilerplate.Middleware.Base.Entity
{
    public class AuditedEntity<TKey> : CreationAuditedEntity<TKey>, IAuditedEntity
    {
        [NonTrackableProperty]
        public int? LastModifierUserId { get; set; }
        [NonTrackableProperty]
        public DateTime? LastModificationTime { get; set; }

        [NonTrackableProperty]
        public User LastModifierUser { get; set; }
    }
}
