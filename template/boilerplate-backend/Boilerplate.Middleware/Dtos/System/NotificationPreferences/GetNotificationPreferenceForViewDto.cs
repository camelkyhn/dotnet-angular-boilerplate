namespace Boilerplate.Middleware.Dtos.System.NotificationPreferences
{
    public class GetNotificationPreferenceForViewDto
    {
        public NotificationPreferenceDto NotificationPreference { get; set; }

        public bool IsEmailRequired { get; set; }
    }
}