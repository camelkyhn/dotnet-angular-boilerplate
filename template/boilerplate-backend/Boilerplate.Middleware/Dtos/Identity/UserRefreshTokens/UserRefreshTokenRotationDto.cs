using System;

namespace Boilerplate.Middleware.Dtos.Identity.UserRefreshTokens
{
    public class UserRefreshTokenRotationDto
    {
        public int UserId { get; set; }
        public Guid FamilyId { get; set; }
#if IMPERSONATION
        public int? ImpersonatorUserId { get; set; }
#endif
        public IssuedUserRefreshTokenDto ReplacementToken { get; set; }
    }
}