namespace Boilerplate.Middleware.Constants
{
    public class Actions
    {
        public const string AssignPermissionToRoles = "AssignPermissionToRoles";
        public const string AssignPermissionsToRole = "AssignPermissionsToRole";
        public const string AssignRoleToUsers = "AssignRoleToUsers";
        public const string AssignRolesToUser = "AssignRolesToUser";
        public const string ChangeEmail = "ChangeEmail";
        public const string ChangePassword = "ChangePassword";
        public const string ConfirmEmail = "ConfirmEmail";
        public const string CreateOrUpdate = "CreateOrUpdate";
        public const string BulkCreateOrUpdate = "BulkCreateOrUpdate";
        public const string Delete = "Delete";
        public const string DeleteAccount = "DeleteAccount";
        public const string DeleteUserImage = "DeleteUserImage";
        public const string DownloadPersonalData = "DownloadPersonalData";
        public const string Get = "Get";
        public const string GetList = "GetList";
        public const string GetProfile = "GetProfile";
        public const string ManageSessions = "ManageSessions";
        public const string ManageTwoFactor = "ManageTwoFactor";
        public const string ResetPassword = "ResetPassword";
        public const string UpdateProfile = "UpdateProfile";
        public const string UpdateUserImage = "UpdateUserImage";
        public const string ViewLoginHistory = "ViewLoginHistory";
        public const string ViewNotifications = "ViewNotifications";
#if IMPERSONATION
        public const string Impersonate = "Impersonate";
#endif
        public const string Send = "Send";
    }
}
