using System.Diagnostics;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Worker.Diagnostics
{
    public static class JobActivities
    {
        public const string SendOutboxMail = "Send outbox mail";
        public const string CleanUpUserRefreshTokens = "Clean up user refresh tokens";
        public const string CleanUpOutboxMails = "Clean up outbox mails";
        public const string CleanUpUserDevices = "Clean up user devices";
        public const string CleanUpUserLoginAttempts = "Clean up user login attempts";
        public const string CleanUpFileRecords = "Clean up file records";
        public const string CleanUpEntityHistoryRecords = "Clean up entity history records";
#if ANNOUNCEMENTS
        public const string SendAnnouncement = "Send announcement";
#endif
        public const string CleanUpNotifications = "Clean up notifications";
        public const string OutboxMailIdTag = "boilerplate.outbox_mail.id";
        public const string OutboxMailAttemptTag = "boilerplate.outbox_mail.attempt";
        public const string DeletedCountTag = "boilerplate.user_refresh_token.deleted_count";
        public const string DeletedOutboxMailCountTag = "boilerplate.outbox_mail.deleted_count";
        public const string DeletedUserDeviceCountTag = "boilerplate.user_device.deleted_count";
        public const string DeletedUserLoginAttemptCountTag = "boilerplate.user_login_attempt.deleted_count";
        public const string DeletedFileRecordCountTag = "boilerplate.file_record.deleted_count";
        public const string DeletedEntityHistoryRecordCountTag = "boilerplate.entity_history_record.deleted_count";
#if ANNOUNCEMENTS
        public const string AnnouncementIdTag = "boilerplate.announcement.id";
        public const string AnnouncementRecipientCountTag = "boilerplate.announcement.recipient_count";
        public const string AnnouncementEmailCountTag = "boilerplate.announcement.email_count";
#endif
        public const string DeletedNotificationCountTag = "boilerplate.notification.deleted_count";

        public static ActivitySource Source { get; } = new(Telemetry.SourceName);
    }
}