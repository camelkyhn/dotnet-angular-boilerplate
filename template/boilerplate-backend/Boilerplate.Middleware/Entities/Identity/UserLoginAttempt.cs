using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Enums.Identity;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Middleware.Entities.Identity
{
    [Table(nameof(UserLoginAttempt), Schema = Areas.Identity)]
    [Index(nameof(UserId), nameof(Time), IsDescending = [false, true])]
    [Index(nameof(Time))]
    public class UserLoginAttempt : Entity<long>
    {
        public DateTime Time { get; set; }
        public UserLoginAttemptResultType ResultType { get; set; }

        [StringLength(MaxLengths.LargeText)]
        public string UserAgent { get; set; }

        [StringLength(MaxLengths.SmallText)]
        public string IpAddress { get; set; }

        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; }
    }
}