using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Helpers;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Storage.Repositories.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Boilerplate.Business.Managers.Identity
{
    public interface IUserDeviceManager
    {
        Task<bool> IsTwoFactorRememberedAsync(User user, CancellationToken cancellationToken = default);

        Task RecordLoginAsync(User user, Guid sessionId, bool isTwoFactorRemembered, CancellationToken cancellationToken = default);

        Task<List<RememberedDeviceDto>> GetRememberedListAsync(User user, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class UserDeviceManager : IUserDeviceManager
    {
        private const int TokenByteLength = 32;
        private const string CookiePath = "/Identity/Account";
        private const string TimeFormat = "yyyy-MM-dd HH:mm 'UTC'";

        private readonly IUserDeviceRepository _userDeviceRepository;
        private readonly IUserNotificationManager _userNotificationManager;
        private readonly ILocalizationHelper _localizationHelper;
        private readonly IAccountTokenHelper _accountTokenHelper;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly AuthorizationOptions _options;
        private readonly ClientOptions _clientOptions;
        private readonly TimeProvider _timeProvider;

        public UserDeviceManager(IUserDeviceRepository userDeviceRepository,
            IUserNotificationManager userNotificationManager,
            ILocalizationHelper localizationHelper,
            IAccountTokenHelper accountTokenHelper,
            IHttpContextAccessor httpContextAccessor,
            IOptions<AuthorizationOptions> options,
            IOptions<ClientOptions> clientOptions,
            TimeProvider timeProvider)
        {
            _userDeviceRepository = userDeviceRepository;
            _userNotificationManager = userNotificationManager;
            _localizationHelper = localizationHelper;
            _accountTokenHelper = accountTokenHelper;
            _httpContextAccessor = httpContextAccessor;
            _options = options.Value;
            _clientOptions = clientOptions.Value;
            _timeProvider = timeProvider;
        }

        private HttpContext HttpContext => _httpContextAccessor.HttpContext;

        public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

        public async Task<bool> IsTwoFactorRememberedAsync(User user, CancellationToken cancellationToken = default)
        {
            var device = await FindAsync(user.Id, cancellationToken);
            return device?.TwoFactorRememberedUntil > GetUtcNow() && device.TwoFactorSecurityStampHash == Hash(user.SecurityStamp);
        }

        public async Task RecordLoginAsync(User user, Guid sessionId, bool isTwoFactorRemembered, CancellationToken cancellationToken = default)
        {
            var now = GetUtcNow();
            var userAgent = ClientHelper.GetUserAgent(HttpContext);
            var ipAddress = ClientHelper.GetIpAddress(HttpContext);
            var device = await FindAsync(user.Id, cancellationToken);
            string token = null;
            if (device == null)
            {
                var hasKnownDevice = await _userDeviceRepository.HasAnyByUserIdAsync(user.Id, cancellationToken);
                token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenByteLength));
                device = await _userDeviceRepository.CreateAsync(new UserDevice
                {
                    UserId = user.Id,
                    TokenHash = Hash(token),
                    UserAgent = userAgent,
                    IpAddress = ipAddress,
                    CreationTime = now,
                    LastLoginTime = now
                }, cancellationToken);
                if (hasKnownDevice)
                {
                    var reportUrl = _clientOptions.BaseUrl.TrimEnd('/') + Urls.ReportLogin + "?token=" + _accountTokenHelper.GenerateLoginReport(user, sessionId, device.Id);
                    var deviceName = GetDeviceName(userAgent);
                    await _userNotificationManager.QueueAsync(user.Id, user.Email, NotificationType.NewDeviceLogin,
                        [deviceName, ipAddress ?? "-", now.ToString(TimeFormat, CultureInfo.InvariantCulture), reportUrl], [deviceName, ipAddress ?? "-"], cancellationToken);
                }
            }
            else
            {
                token = ReadCookie();
                await _userDeviceRepository.RecordLoginAsync(device.Id, now, userAgent, ipAddress, cancellationToken);
            }

            if (isTwoFactorRemembered)
            {
                await _userDeviceRepository.RememberTwoFactorAsync(device.Id, now + _options.TwoFactor.RememberDeviceLifetime, Hash(user.SecurityStamp), cancellationToken);
            }

            HttpContext?.Response.Cookies.Append(_options.Device.CookieName, token, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = CookiePath,
                IsEssential = true,
                Expires = new DateTimeOffset(now + _options.Device.Lifetime, TimeSpan.Zero)
            });
        }

        public async Task<List<RememberedDeviceDto>> GetRememberedListAsync(User user, CancellationToken cancellationToken = default)
        {
            var currentDevice = await FindAsync(user.Id, cancellationToken);
            var devices = await _userDeviceRepository.GetRememberedListByUserIdAsync(user.Id, GetUtcNow(), Hash(user.SecurityStamp), cancellationToken);
            return devices.Select(device => new RememberedDeviceDto
            {
                Id = device.Id,
                UserAgent = device.UserAgent,
                IpAddress = device.IpAddress,
                LastLoginTime = device.LastLoginTime,
                RememberedUntil = device.TwoFactorRememberedUntil.GetValueOrDefault(),
                IsCurrent = device.Id == currentDevice?.Id
            }).ToList();
        }

        private async Task<UserDevice> FindAsync(int userId, CancellationToken cancellationToken)
        {
            var token = ReadCookie();
            return string.IsNullOrWhiteSpace(token) ? null : await _userDeviceRepository.GetByTokenHashAsync(userId, Hash(token), cancellationToken);
        }

        private string ReadCookie()
        {
            return HttpContext?.Request.Cookies[_options.Device.CookieName];
        }

        private string GetDeviceName(string userAgent)
        {
            var (browser, operatingSystem) = UserAgentHelper.Parse(userAgent);
            if (browser == null || operatingSystem == null)
            {
                return browser ?? operatingSystem ?? _localizationHelper.Localize(Texts.UnknownDevice);
            }

            return _localizationHelper.Localize(Texts.BrowserOnOperatingSystem, browser, operatingSystem);
        }

        private DateTime GetUtcNow()
        {
            return _timeProvider.GetUtcNow().UtcDateTime;
        }
    }
}