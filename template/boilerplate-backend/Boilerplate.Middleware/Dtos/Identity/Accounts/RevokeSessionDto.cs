using System;
using System.ComponentModel.DataAnnotations;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class RevokeSessionDto
    {
        [Required]
        public Guid? SessionId { get; set; }
    }
}