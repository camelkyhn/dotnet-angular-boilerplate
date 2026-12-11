using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Storage.Repositories.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Boilerplate.Business.Services.Identity
{
    public interface IEmailChangeService
    {
        Task RequestAsync(ChangeEmailDto dto, CancellationToken cancellationToken = default);

        Task ConfirmAsync(ConfirmEmailChangeDto dto, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class EmailChangeService : Service, IEmailChangeService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordVerificationManager _passwordVerificationManager;
        private readonly IAccountTokenHelper _accountTokenHelper;
        private readonly IOutboxMailManager _outboxMailManager;
        private readonly IUserNotificationManager _userNotificationManager;
        private readonly IUserRefreshTokenManager _userRefreshTokenManager;
        private readonly ClientOptions _clientOptions;

        public EmailChangeService(ServiceContext serviceContext,
            IUserRepository userRepository,
            IPasswordVerificationManager passwordVerificationManager,
            IAccountTokenHelper accountTokenHelper,
            IOutboxMailManager outboxMailManager,
            IUserNotificationManager userNotificationManager,
            IUserRefreshTokenManager userRefreshTokenManager,
            IOptions<ClientOptions> clientOptions) : base(serviceContext)
        {
            _userRepository = userRepository;
            _passwordVerificationManager = passwordVerificationManager;
            _accountTokenHelper = accountTokenHelper;
            _outboxMailManager = outboxMailManager;
            _userNotificationManager = userNotificationManager;
            _userRefreshTokenManager = userRefreshTokenManager;
            _clientOptions = clientOptions.Value;
        }

        public async Task RequestAsync(ChangeEmailDto dto, CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetAsync(AppSession.UserId.GetValueOrDefault(), cancellationToken) ?? throw new NotFoundException(nameof(User));
            var isVerified = await _passwordVerificationManager.VerifyAsync(user, dto.Password);
            if (!isVerified)
            {
                throw new BusinessRuleException(Errors.CurrentPassword);
            }

            var newEmail = User.NormalizeEmail(dto.NewEmail);
            if (string.Equals(newEmail, user.Email, StringComparison.OrdinalIgnoreCase))
            {
                throw new BusinessRuleException(Errors.SameEmail);
            }

            var isEmailTaken = await _userRepository.IsEmailTakenAsync(newEmail, user.Id, cancellationToken);
            if (isEmailTaken)
            {
                throw new BusinessRuleException(Errors.EmailTaken, StatusCodes.Status409Conflict);
            }

            var callbackUrl = _clientOptions.BaseUrl.TrimEnd('/') + Urls.ConfirmEmailChange + "?token=" + _accountTokenHelper.GenerateEmailChange(user, newEmail);
            await _outboxMailManager.QueueAsync(new MailDto
            {
                ToEmailAddressList = new List<string> { newEmail },
                Subject = L(Titles.EmailChange),
                Message = L(Messages.EmailChange, callbackUrl),
                IsBodyPlainText = false
            }, cancellationToken);
        }

        public async Task ConfirmAsync(ConfirmEmailChangeDto dto, CancellationToken cancellationToken = default)
        {
            var request = _accountTokenHelper.GetEmailChange(dto.Token);
            var user = request == null ? null : await _userRepository.GetAsync(request.UserId, cancellationToken);
            if (user == null || !_accountTokenHelper.IsValid(dto.Token, user, AccountTokenPurposeType.ChangeEmail))
            {
                throw new BusinessRuleException(Errors.InvalidEmailChangeLink);
            }

            var isEmailTaken = await _userRepository.IsEmailTakenAsync(request.NewEmail, user.Id, cancellationToken);
            if (isEmailTaken)
            {
                throw new BusinessRuleException(Errors.EmailTaken, StatusCodes.Status409Conflict);
            }

            var oldEmail = user.Email;
            user.Email = request.NewEmail;
            user.IsEmailConfirmed = true;
            user.SecurityStamp = Guid.NewGuid().ToString();
            await using (var transaction = await _userRepository.BeginTransactionAsync(cancellationToken))
            {
                await _userRepository.UpdateAsync(user, cancellationToken);
                await _userNotificationManager.QueueAsync(user.Id, oldEmail, NotificationType.EmailChanged, [request.NewEmail], [request.NewEmail], cancellationToken);
                await transaction.CommitAsync(CancellationToken.None);
            }

            await _userRefreshTokenManager.RevokeAllAsync(user.Id);
            await NotifyEntityChangeAsync(nameof(User), user.Id, EntityChangeAction.Updated);
        }
    }
}