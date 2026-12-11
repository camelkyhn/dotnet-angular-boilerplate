using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Middleware.Entities.Identity
{
    [Table(nameof(UserLogin), Schema = Areas.Identity)]
    [Index(nameof(LoginProvider), nameof(ProviderKey), IsUnique = true)]
    [Index(nameof(UserId))]
    public class UserLogin : Entity<long>
    {
        [Required]
        [StringLength(MaxLengths.TinyText, MinimumLength = MinLengths.TinyText)]
        public string LoginProvider { get; set; }

        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string ProviderKey { get; set; }

        public DateTime CreationTime { get; set; }

        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; }
    }
}