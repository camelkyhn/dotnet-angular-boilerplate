using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.Constants
{
    public class Messages
    {
        public const string AccountAlreadyExists = "AccountAlreadyExistsMessage";
        public const string EmailChange = "EmailChangeMessage";
        public const string EmailConfirmation = "EmailConfirmationMessage";
        public const string ResetPassword = "ResetPasswordMessage";

#if ANNOUNCEMENTS
        public const string AnnouncementNotificationFooter = "AnnouncementNotificationFooter";
        public const string AnnouncementNotificationAttachments = "AnnouncementNotificationAttachments";
        public const string AnnouncementNotificationLink = "AnnouncementNotificationLink";

#endif
        public static string Notification(NotificationType type) => type + "NotificationMessage";
    }
}