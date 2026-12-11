using System.Collections.Generic;
using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Business.Constants
{
    public static class NotificationPreferences
    {
        public static readonly IReadOnlyList<NotificationType> ConfigurableTypes =
        [
#if ANNOUNCEMENTS
            NotificationType.Announcement,
#endif
            NotificationType.NewDeviceLogin,
            NotificationType.PasswordChanged,
            NotificationType.PasswordReset,
            NotificationType.EmailChanged,
            NotificationType.TwoFactorEnabled,
            NotificationType.TwoFactorDisabled,
            NotificationType.RecoveryCodeUsed,
            NotificationType.RecoveryCodesRegenerated
        ];

        public static readonly IReadOnlySet<NotificationType> RequiredEmailTypes = new HashSet<NotificationType>
        {
            NotificationType.PasswordChanged,
            NotificationType.PasswordReset,
            NotificationType.EmailChanged,
            NotificationType.TwoFactorDisabled,
            NotificationType.RecoveryCodeUsed,
            NotificationType.AccountDeleted
        };
    }
}