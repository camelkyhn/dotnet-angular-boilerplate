using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.Helpers;
using Boilerplate.Middleware.System.Options;
using Microsoft.Extensions.Options;

namespace Boilerplate.Business.Managers.Identity
{
    public interface IAccountMailManager
    {
        Task QueueEmailConfirmationAsync(User user, CancellationToken cancellationToken = default);

        Task QueueExistingAccountAsync(User user, CancellationToken cancellationToken = default);

        Task QueueResetPasswordAsync(User user, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class AccountMailManager : IAccountMailManager
    {
        private readonly IOutboxMailManager _outboxMailManager;
        private readonly IAccountTokenHelper _accountTokenHelper;
        private readonly ILocalizationHelper _localizationHelper;
        private readonly ClientOptions _clientOptions;

        public AccountMailManager(IOutboxMailManager outboxMailManager, IAccountTokenHelper accountTokenHelper, ILocalizationHelper localizationHelper, IOptions<ClientOptions> clientOptions)
        {
            _outboxMailManager = outboxMailManager;
            _accountTokenHelper = accountTokenHelper;
            _localizationHelper = localizationHelper;
            _clientOptions = clientOptions.Value;
        }

        public async Task QueueEmailConfirmationAsync(User user, CancellationToken cancellationToken = default)
        {
            var callbackUrl = GetClientUrl(Urls.ConfirmEmail, user, AccountTokenPurposeType.ConfirmEmail);
            await QueueAsync(user, Titles.EmailConfirmation, Messages.EmailConfirmation, [callbackUrl], cancellationToken);
        }

        public async Task QueueExistingAccountAsync(User user, CancellationToken cancellationToken = default)
        {
            if (!user.IsEmailConfirmed)
            {
                await QueueEmailConfirmationAsync(user, cancellationToken);
                return;
            }

            var clientUrl = _clientOptions.BaseUrl.TrimEnd('/');
            await QueueAsync(user, Titles.AccountAlreadyExists, Messages.AccountAlreadyExists, [clientUrl + Urls.Login, clientUrl + Urls.ForgotPassword], cancellationToken);
        }

        public async Task QueueResetPasswordAsync(User user, CancellationToken cancellationToken = default)
        {
            var callbackUrl = GetClientUrl(Urls.ResetPassword, user, AccountTokenPurposeType.ResetPassword);
            await QueueAsync(user, Titles.ResetPassword, Messages.ResetPassword, [callbackUrl], cancellationToken);
        }

        private async Task QueueAsync(User user, string titleKey, string messageKey, object[] messageArguments, CancellationToken cancellationToken)
        {
            await _outboxMailManager.QueueAsync(new MailDto
            {
                ToEmailAddressList = new List<string> { user.Email },
                Subject = _localizationHelper.Localize(titleKey),
                Message = _localizationHelper.Localize(messageKey, messageArguments),
                IsBodyPlainText = false
            }, cancellationToken);
        }

        private string GetClientUrl(string path, User user, AccountTokenPurposeType purposeType)
        {
            var token = _accountTokenHelper.Generate(user, purposeType);
            return _clientOptions.BaseUrl.TrimEnd('/') + path + "?userId=" + user.Id.ToString(CultureInfo.InvariantCulture) + "&token=" + token;
        }
    }
}