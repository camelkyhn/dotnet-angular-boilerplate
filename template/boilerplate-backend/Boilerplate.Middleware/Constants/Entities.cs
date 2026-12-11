namespace Boilerplate.Middleware.Constants
{
    public class Entities
    {
        public class Users
        {
            public const string AdminFirstName = "Admin";
            public const string AdminLastName = "User";
            public const string AdminUserName = "admin";
            public const string AdminEmail = "admin@boilerplate.com";
            public const string AdminPhoneNumber = "+905555555550";
            public const string SupportFirstName = "Support";
            public const string SupportLastName = "User";
            public const string SupportUserName = "support";
            public const string SupportEmail = "support@boilerplate.com";
            public const string SupportPhoneNumber = "+905555555551";
            public const string DeletedFirstName = "Deleted";
            public const string DeletedLastName = "User";
            public const string DeletedUserNamePrefix = "deleted-";
            public const string DeletedEmailDomain = "@deleted.invalid";
        }

        public class Roles
        {
            public const string Admin = "Admin";
            public const string Member = "Member";
            public const string Support = "Support";
        }

        public class ApplicationVariables
        {
            public const string IsRegistrationEnabled = "IsRegistrationEnabled";
            public const string IsMaintenanceModeEnabled = "IsMaintenanceModeEnabled";
            public const string MaintenanceMessage = "MaintenanceMessage";
        }
    }
}
