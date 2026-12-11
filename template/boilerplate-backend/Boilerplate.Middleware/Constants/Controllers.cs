namespace Boilerplate.Middleware.Constants
{
    public class Controllers
    {
        public const string Account = "Account";
        public const string ApplicationVariable = "ApplicationVariable";
#if GEO
        public const string City = "City";
#endif
#if GEO
        public const string Country = "Country";
#endif
        public const string EntityHistoryRecord = "EntityHistoryRecord";
        public const string FileRecord = "FileRecord";
#if ANNOUNCEMENTS
        public const string Announcement = "Announcement";
#endif
        public const string Permission = "Permission";
        public const string Role = "Role";
        public const string RolePermission = "RolePermission";
#if GEO
        public const string State = "State";
#endif
        public const string User = "User";
#if IMPERSONATION
        public const string UserImpersonation = "UserImpersonation";
#endif
        public const string UserRole = "UserRole";
    }
}
