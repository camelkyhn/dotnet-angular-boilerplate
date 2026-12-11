namespace Boilerplate.Middleware.Constants
{
    public class Errors
    {
        public const string UnauthorizedRequest = "UnauthorizedRequest";
        public const string ForbiddenRequest = "ForbiddenRequest";
        public const string NotFound = "NotFoundError";
        public const string Unexpected = "UnexpectedError";
        public const string Validation = "ValidationError";
        public const string TooManyRequests = "TooManyRequests";
        public const string RequestTooLarge = "RequestTooLarge";
        public const string InvalidRequest = "InvalidRequest";
        public const string SessionExpired = "SessionExpiredErrorMessage";
        public const string AccountCannotBeDeleted = "AccountCannotBeDeleted";
#if IMPERSONATION
        public const string UserCannotBeImpersonated = "UserCannotBeImpersonated";
        public const string NotImpersonating = "NotImpersonating";
#endif
        public const string RegistrationDisabled = "RegistrationDisabled";
        public const string MaintenanceMode = "MaintenanceMode";
        public const string InvalidApplicationVariableValue = "InvalidApplicationVariableValue";
#if ANNOUNCEMENTS
        public const string AnnouncementCannotBeChanged = "AnnouncementCannotBeChanged";
        public const string AnnouncementCannotBeSent = "AnnouncementCannotBeSent";
        public const string AnnouncementCannotBeCancelled = "AnnouncementCannotBeCancelled";
        public const string AnnouncementChannelRequired = "AnnouncementChannelRequired";
        public const string AnnouncementExpirationTooEarly = "AnnouncementExpirationTooEarly";
        public const string InvalidAnnouncementLink = "InvalidAnnouncementLink";
        public const string InvalidAnnouncementFile = "InvalidAnnouncementFile";
        public const string AnnouncementFileTooLarge = "AnnouncementFileTooLarge";
        public const string AnnouncementFileNotFound = "AnnouncementFileNotFound";
#endif
        public const string AlreadyConfirmedEmail = "AlreadyConfirmedEmail";
        public const string BotCheckFailed = "BotCheckFailed";
#if GEO
        public const string CountryCodeTaken = "CountryCodeTaken";
#endif
        public const string ConfirmNewPassword = "ConfirmNewPasswordRule";
        public const string ConfirmPassword = "ConfirmPasswordRule";
        public const string CurrentPassword = "WrongCurrentPassword";
        public const string EmailTaken = "EmailTaken";
#if EXTERNAL_LOGIN
        public const string ExternalLoginEmailMissing = "ExternalLoginEmailMissing";
        public const string ExternalLoginEmailNotVerified = "ExternalLoginEmailNotVerified";
        public const string ExternalLoginFailed = "ExternalLoginFailed";
#endif
        public const string ExpiredToken = "ExpiredToken";
        public const string ExpiredTwoFactorLogin = "ExpiredTwoFactorLogin";
        public const string ImageTooLarge = "ImageTooLarge";
#if GEO
        public const string InvalidCity = "InvalidCity";
#endif
#if GEO
        public const string InvalidCountry = "InvalidCountry";
#endif
        public const string InvalidCropArea = "InvalidCropArea";
        public const string InvalidImage = "InvalidImage";
        public const string InvalidSortBy = "InvalidSortBy";
        public const string InvalidEmailChangeLink = "InvalidEmailChangeLink";
        public const string InvalidReportLoginLink = "InvalidReportLoginLink";
#if GEO
        public const string InvalidState = "InvalidState";
#endif
        public const string LoginConfirmEmail = "LoginConfirmEmail";
        public const string Password = "PasswordRule";
        public const string PhoneNumber = "PhoneNumberRule";
        public const string PhoneNumberTaken = "PhoneNumberTaken";
        public const string RequiredField = "RequiredField";
        public const string SameEmail = "SameEmail";
        public const string RoleNameTaken = "RoleNameTaken";
        public const string RolePermissionTaken = "RolePermissionTaken";
        public const string TwoFactorAlreadyEnabled = "TwoFactorAlreadyEnabled";
        public const string TwoFactorNotEnabled = "TwoFactorNotEnabled";
        public const string TwoFactorNotSetUp = "TwoFactorNotSetUp";
        public const string ResetPasswordUserIdNotFound = "ResetPasswordUserIdNotFound";
        public const string UserIdNotFound = "UserIdNotFound";
        public const string UserNameTaken = "UserNameTaken";
        public const string UserRoleTaken = "UserRoleTaken";
        public const string WrongLoginAttempt = "WrongLoginAttempt";
        public const string WrongTwoFactorCode = "WrongTwoFactorCode";
    }
}