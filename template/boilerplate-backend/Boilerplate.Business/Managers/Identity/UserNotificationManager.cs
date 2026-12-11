using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Middleware.Dtos.System.Notifications;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Helpers;
using Boilerplate.Middleware.System.Options;
using Microsoft.Extensions.Options;

namespace Boilerplate.Business.Managers.Identity
{
    public interface IUserNotificationManager
    {
        Task QueueAsync(int userId, string email, NotificationType type, IReadOnlyList<object> mailDetails, IReadOnlyList<string> notificationDetails, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class UserNotificationManager : IUserNotificationManager
    {
        private readonly IOutboxMailManager _outboxMailManager;
        private readonly INotificationManager _notificationManager;
        private readonly ILocalizationHelper _localizationHelper;
        private readonly ClientOptions _clientOptions;

        public UserNotificationManager(IOutboxMailManager outboxMailManager, INotificationManager notificationManager, ILocalizationHelper localizationHelper, IOptions<ClientOptions> clientOptions)
        {
            _outboxMailManager = outboxMailManager;
            _notificationManager = notificationManager;
            _localizationHelper = localizationHelper;
            _clientOptions = clientOptions.Value;
        }

        public async Task QueueAsync(int userId, string email, NotificationType type, IReadOnlyList<object> mailDetails, IReadOnlyList<string> notificationDetails, CancellationToken cancellationToken = default)
        {
            var preference = await _notificationManager.GetPreferenceAsync(userId, type, cancellationToken);
            if (preference.IsEmailEnabled)
            {
                var forgotPasswordUrl = _clientOptions.BaseUrl.TrimEnd('/') + Urls.ForgotPassword;
                await _outboxMailManager.QueueAsync(new MailDto
                {
                    ToEmailAddressList = new List<string> { email },
                    Subject = _localizationHelper.Localize(Titles.Notification(type)),
                    Message = _localizationHelper.Localize(Messages.Notification(type), [forgotPasswordUrl, .. mailDetails.Select(detail => WebUtility.HtmlEncode(detail?.ToString()))]),
                    IsBodyPlainText = false
                }, cancellationToken);
            }

            if (type != NotificationType.AccountDeleted && preference.IsInAppEnabled)
            {
                await _notificationManager.CreateAsync(new CreateOrUpdateNotificationDto
                {
                    UserId = userId,
                    Type = type,
                    Details = [.. notificationDetails]
                }, cancellationToken);
            }
        }
    }
}