using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.Constants
{
    public class Titles
    {
        public const string AccountAlreadyExists = "AccountAlreadyExistsTitle";
        public const string EmailChange = "EmailChangeTitle";
        public const string EmailConfirmation = "EmailConfirmationTitle";
        public const string ResetPassword = "ResetPasswordTitle";

#if ANNOUNCEMENTS
        public const string AnnouncementNotification = "AnnouncementNotificationTitle";

#endif
        public static string Notification(NotificationType type) => type + "NotificationTitle";
    }
}