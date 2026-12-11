namespace Boilerplate.Middleware.Constants
{
    public class Cache
    {
        public class Sessions
        {
            public const string RevokedKeyPrefix = "Session.Revoked.";
        }

#if EXTERNAL_LOGIN
        public class ExternalLogins
        {
            public const string RedeemedKeyPrefix = "ExternalLogin.Redeemed.";
        }

#endif
        public class Lists
        {
            public const string ApplicationVariable = "List.ApplicationVariable";
        }
    }
}