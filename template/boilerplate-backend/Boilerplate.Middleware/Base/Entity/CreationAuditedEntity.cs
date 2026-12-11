using Boilerplate.Middleware.Entities.Identity;
using System;
using Boilerplate.Middleware.Attributes;

namespace Boilerplate.Middleware.Base.Entity
{
    public class CreationAuditedEntity<TKey> : Entity<TKey>, ICreationAuditedEntity
    {
        [NonTrackableProperty]
        public int? CreatorUserId { get; set; }
        [NonTrackableProperty]
        public DateTime CreationTime { get; set; }

        [NonTrackableProperty]
        public User CreatorUser { get; set; }
    }
}
