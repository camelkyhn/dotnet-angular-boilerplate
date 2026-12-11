namespace Boilerplate.Middleware.Enums.System
{
    public enum NotificationType
    {
        PasswordChanged,
        PasswordReset,
        TwoFactorEnabled,
        TwoFactorDisabled,
        RecoveryCodeUsed,
        RecoveryCodesRegenerated,
        AccountDeleted,
        NewDeviceLogin,
#if ANNOUNCEMENTS
        EmailChanged,
        Announcement
#else
        EmailChanged
#endif
    }
}