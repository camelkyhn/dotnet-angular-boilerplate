namespace Boilerplate.Middleware.Constants
{
    public class Claims
    {
        public const string Id = "Id";
        public const string Email = "Email";
        public const string UserName = "UserName";
        public const string Permissions = "Permissions";
        public const string SessionId = "SessionId";
#if IMPERSONATION
        public const string ImpersonatorId = "ImpersonatorId";
        public const string ImpersonatorName = "ImpersonatorName";
#endif
    }
}
