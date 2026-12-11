using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Attributes;
#if GEO
using Boilerplate.Middleware.Entities.Geo;
#endif
using Boilerplate.Middleware.Entities.System;

namespace Boilerplate.Middleware.Entities.Identity
{
    [Table(nameof(User), Schema = Areas.Identity)]
    [Index(nameof(NormalizedUserName), IsUnique = true)]
    [Index(nameof(Email), IsUnique = true)]
    [Index(nameof(PhoneNumber), IsUnique = true)]
    [TrackableEntity(GetPermission = Permissions.IdentityUserGet)]
    public class User : FullAuditedEntity<int>
    {
        [Required]
        [StringLength(MaxLengths.TinyText, MinimumLength = MinLengths.TinyText)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(MaxLengths.TinyText, MinimumLength = MinLengths.TinyText)]
        public string LastName { get; set; }

        [NonTrackableProperty]
        public string FullName { get; private set; }

        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string UserName { get; set; }

        [StringLength(MaxLengths.LargeText)]
        [NonTrackableProperty]
        public string NormalizedUserName { get; private set; }

        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string Email
        {
            get;
            set => field = NormalizeEmail(value);
        }

        [StringLength(MaxLengths.TinyText)]
        public string PhoneNumber { get; set; }

        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        [NonTrackableProperty]
        public string PasswordHash { get; set; }

        public bool IsEmailEnabled { get; set; }

        public bool IsSmsEnabled { get; set; }

        [StringLength(MaxLengths.GuidText, MinimumLength = MinLengths.GuidText)]
        [NonTrackableProperty]
        public string SecurityStamp { get; set; }

        public bool IsEmailConfirmed { get; set; }

        public bool IsPhoneNumberConfirmed { get; set; }

        public bool IsTwoFactorEnabled { get; set; }

        [StringLength(MaxLengths.MediumText)]
        [NonTrackableProperty]
        public string TwoFactorSecret { get; set; }

        [NonTrackableProperty]
        public long? TwoFactorTimeStep { get; set; }

        public short AccessFailedCount { get; set; }

        public bool IsLockoutEnabled { get; set; }

        public DateTime? LockoutEnd { get; set; }

#if GEO
        public int? AddressId { get; set; }

#endif
        public Guid? ImageFileRecordId { get; set; }

#if GEO
        [ForeignKey(nameof(AddressId))]
        public Address Address { get; set; }

#endif
        [ForeignKey(nameof(ImageFileRecordId))]
        public FileRecord ImageFileRecord { get; set; }

        public virtual ICollection<UserRole> UserRoles { get; set; }

        public static string NormalizeEmail(string email)
        {
            return email?.Trim().ToLowerInvariant();
        }

        public static string NormalizeUserName(string userName)
        {
            return userName?.ToLowerInvariant();
        }
    }
}
