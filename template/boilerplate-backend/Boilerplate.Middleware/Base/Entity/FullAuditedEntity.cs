using Boilerplate.Middleware.Entities.Identity;
using System;
using Boilerplate.Middleware.Attributes;

namespace Boilerplate.Middleware.Base.Entity
{
    public class FullAuditedEntity<TKey> : AuditedEntity<TKey>, IFullAuditedEntity
    {
        public bool IsDeleted { get; set; }
        [NonTrackableProperty]
        public int? DeleterUserId { get; set; }
        [NonTrackableProperty]
        public DateTime? DeletionTime { get; set; }

        [NonTrackableProperty]
        public User DeleterUser { get; set; }
    }
}
