using System.Diagnostics.Metrics;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Worker.Diagnostics
{
    public sealed class JobMetrics
    {
        public const string SentOutboxMailsName = "boilerplate.outbox_mail.sent";
        public const string RetriedOutboxMailsName = "boilerplate.outbox_mail.retried";
        public const string FailedOutboxMailsName = "boilerplate.outbox_mail.failed";
        public const string DeletedUserRefreshTokensName = "boilerplate.user_refresh_token.deleted";
        public const string DeletedOutboxMailsName = "boilerplate.outbox_mail.deleted";
        public const string DeletedUserDevicesName = "boilerplate.user_device.deleted";
        public const string DeletedUserLoginAttemptsName = "boilerplate.user_login_attempt.deleted";
        public const string DeletedFileRecordsName = "boilerplate.file_record.deleted";
        public const string DeletedEntityHistoryRecordsName = "boilerplate.entity_history_record.deleted";
#if ANNOUNCEMENTS
        public const string SentAnnouncementsName = "boilerplate.announcement.sent";
#endif
        public const string DeletedNotificationsName = "boilerplate.notification.deleted";

        public JobMetrics(IMeterFactory meterFactory)
        {
            var meter = meterFactory.Create(Telemetry.SourceName);
            SentOutboxMails = meter.CreateCounter<long>(SentOutboxMailsName, "{mail}", "The outbox mails that were sent.");
            RetriedOutboxMails = meter.CreateCounter<long>(RetriedOutboxMailsName, "{mail}", "The outbox mails that failed and were scheduled for another attempt.");
            FailedOutboxMails = meter.CreateCounter<long>(FailedOutboxMailsName, "{mail}", "The outbox mails that were given up after the maximum attempt count.");
            DeletedUserRefreshTokens = meter.CreateCounter<long>(DeletedUserRefreshTokensName, "{token}", "The expired or revoked user refresh tokens that were deleted.");
            DeletedOutboxMails = meter.CreateCounter<long>(DeletedOutboxMailsName, "{mail}", "The sent or failed outbox mails that were deleted after the retention period.");
            DeletedUserDevices = meter.CreateCounter<long>(DeletedUserDevicesName, "{device}", "The user devices that were deleted because they were not used within the retention period.");
            DeletedUserLoginAttempts = meter.CreateCounter<long>(DeletedUserLoginAttemptsName, "{attempt}", "The login attempts that were deleted after the retention period.");
            DeletedFileRecords = meter.CreateCounter<long>(DeletedFileRecordsName, "{file}", "The soft deleted file records whose contents were deleted after the retention period.");
            DeletedEntityHistoryRecords = meter.CreateCounter<long>(DeletedEntityHistoryRecordsName, "{record}", "The entity history records that were deleted after the retention period.");
#if ANNOUNCEMENTS
            SentAnnouncements = meter.CreateCounter<long>(SentAnnouncementsName, "{announcement}", "The announcements that were delivered to their audienceType.");
#endif
            DeletedNotifications = meter.CreateCounter<long>(DeletedNotificationsName, "{notification}", "The notifications that were deleted after the retention period or the expiry of their announcement.");
        }

        public Counter<long> SentOutboxMails { get; }
        public Counter<long> RetriedOutboxMails { get; }
        public Counter<long> FailedOutboxMails { get; }
        public Counter<long> DeletedUserRefreshTokens { get; }
        public Counter<long> DeletedOutboxMails { get; }
        public Counter<long> DeletedUserDevices { get; }
        public Counter<long> DeletedUserLoginAttempts { get; }
        public Counter<long> DeletedFileRecords { get; }
        public Counter<long> DeletedEntityHistoryRecords { get; }
#if ANNOUNCEMENTS
        public Counter<long> SentAnnouncements { get; }
#endif
        public Counter<long> DeletedNotifications { get; }
    }
}