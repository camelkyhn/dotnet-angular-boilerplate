using System;

namespace Boilerplate.Middleware.Dtos.Identity.UserRefreshTokens
{
    public class IssuedUserRefreshTokenDto
    {
        public string Token { get; set; }
        public Guid FamilyId { get; set; }
        public DateTime ExpirationTime { get; set; }
        public bool IsPersistent { get; set; }
    }
}