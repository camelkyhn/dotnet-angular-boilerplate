using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
#if GEO
using Boilerplate.Business.Managers.Geo;
#endif
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
#if GEO
using Boilerplate.Middleware.Dtos.Geo.Addresses;
#endif
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Storage.Repositories;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Storage.Stores;

namespace Boilerplate.Business.Services.Identity
{
    public interface IPersonalDataService
    {
        Task<PersonalDataFileDto> DownloadAsync(CancellationToken cancellationToken = default);

        Task DeleteAccountAsync(ConfirmPasswordDto dto, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class PersonalDataService : Service, IPersonalDataService
    {
        public const string ContentType = "application/zip";
        public const string DataEntryName = "personal-data.json";
        public const string ImageEntryName = "profile-image";

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IUserRepository _userRepository;
        private readonly IUserRoleRepository _userRoleRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IEntityHistoryRecordRepository _entityHistoryRecordRepository;
        private readonly IRepository<Guid, FileRecord> _fileRecordRepository;
        private readonly IOutboxMailRepository _outboxMailRepository;
#if GEO
        private readonly IAddressManager _addressManager;
#endif
        private readonly IUserRefreshTokenManager _userRefreshTokenManager;
        private readonly IUserDeviceRepository _userDeviceRepository;
        private readonly IUserLoginAttemptRepository _userLoginAttemptRepository;
#if EXTERNAL_LOGIN
        private readonly IUserLoginRepository _userLoginRepository;
#endif
        private readonly INotificationRepository _notificationRepository;
        private readonly IPasswordVerificationManager _passwordVerificationManager;
        private readonly IUserNotificationManager _userNotificationManager;
        private readonly IFileStore _fileStore;
        private readonly TimeProvider _timeProvider;

        public PersonalDataService(ServiceContext serviceContext,
            IUserRepository userRepository,
            IUserRoleRepository userRoleRepository,
            IRoleRepository roleRepository,
            IEntityHistoryRecordRepository entityHistoryRecordRepository,
            IRepository<Guid, FileRecord> fileRecordRepository,
            IOutboxMailRepository outboxMailRepository,
#if GEO
            IAddressManager addressManager,
#endif
            IUserRefreshTokenManager userRefreshTokenManager,
            IUserDeviceRepository userDeviceRepository,
            IUserLoginAttemptRepository userLoginAttemptRepository,
#if EXTERNAL_LOGIN
            IUserLoginRepository userLoginRepository,
#endif
            INotificationRepository notificationRepository,
            IPasswordVerificationManager passwordVerificationManager,
            IUserNotificationManager userNotificationManager,
            IFileStore fileStore,
            TimeProvider timeProvider) : base(serviceContext)
        {
            _userRepository = userRepository;
            _userRoleRepository = userRoleRepository;
            _roleRepository = roleRepository;
            _entityHistoryRecordRepository = entityHistoryRecordRepository;
            _fileRecordRepository = fileRecordRepository;
            _outboxMailRepository = outboxMailRepository;
#if GEO
            _addressManager = addressManager;
#endif
            _userRefreshTokenManager = userRefreshTokenManager;
            _userDeviceRepository = userDeviceRepository;
            _userLoginAttemptRepository = userLoginAttemptRepository;
#if EXTERNAL_LOGIN
            _userLoginRepository = userLoginRepository;
#endif
            _notificationRepository = notificationRepository;
            _passwordVerificationManager = passwordVerificationManager;
            _userNotificationManager = userNotificationManager;
            _fileStore = fileStore;
            _timeProvider = timeProvider;
        }

        public async Task<PersonalDataFileDto> DownloadAsync(CancellationToken cancellationToken = default)
        {
            var user = await GetCurrentUserAsync(cancellationToken);
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var roleIdList = await _userRoleRepository.GetUserRoleIdListAsync(user.Id, cancellationToken);
            var historyRecords = await _entityHistoryRecordRepository.GetListByEntityAsync(nameof(User), user.Id.ToString(CultureInfo.InvariantCulture), cancellationToken);
            var userDeviceList = await _userDeviceRepository.GetListByUserIdAsync(user.Id, cancellationToken);
            var userLoginAttemptList = await _userLoginAttemptRepository.GetListByUserIdAsync(user.Id, cancellationToken);
            var notificationList = await _notificationRepository.GetListByUserIdAsync(user.Id, cancellationToken);
            var data = new
            {
                ExportTime = now,
                Profile = new
                {
                    user.Id,
                    user.FirstName,
                    user.LastName,
                    user.UserName,
                    user.Email,
                    user.PhoneNumber,
                    user.IsEmailConfirmed,
                    user.IsPhoneNumberConfirmed,
                    user.IsEmailEnabled,
                    user.IsSmsEnabled,
                    user.IsTwoFactorEnabled,
                    user.IsLockoutEnabled,
                    user.CreationTime,
                    user.LastModificationTime
                },
#if GEO
                Address = user.AddressId == null ? null : await FindAddressAsync(user.AddressId.Value, cancellationToken),
#endif
                Roles = await _roleRepository.GetNameListAsync(roleIdList, cancellationToken),
#if EXTERNAL_LOGIN
                ExternalLogins = await _userLoginRepository.GetLoginProviderListAsync(user.Id, cancellationToken),
#endif
                Sessions = await _userRefreshTokenManager.GetSessionListAsync(user.Id, AppSession.SessionId, cancellationToken),
                Devices = userDeviceList.Select(x => new
                {
                    x.UserAgent,
                    x.IpAddress,
                    x.CreationTime,
                    x.LastLoginTime,
                    x.TwoFactorRememberedUntil
                }),
                LoginHistory = userLoginAttemptList.Select(x => new
                {
                    x.Time,
                    Result = x.ResultType,
                    x.UserAgent,
                    x.IpAddress
                }),
                Notifications = notificationList.Select(x => new
                {
                    x.Type,
                    x.Details,
#if ANNOUNCEMENTS
                    x.Announcement?.Title,
#endif
                    x.CreationTime,
                    x.ReadTime
                }),
                History = historyRecords.Select(x => new
                {
                    x.DateTime,
                    Action = x.EntityChangeAction,
                    Changes = JsonSerializer.Deserialize<JsonElement>(x.EntityPropertyChangeDictionary)
                })
            };

            var image = user.ImageFileRecordId == null ? null : await _fileRecordRepository.GetAsync(user.ImageFileRecordId.Value, cancellationToken);
            var imageContent = image == null ? null : await _fileStore.ReadAsync(image.Id, cancellationToken);
            await using var stream = new MemoryStream();
            await using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                await using (var entryStream = await archive.CreateEntry(DataEntryName).OpenAsync(cancellationToken))
                {
                    await JsonSerializer.SerializeAsync(entryStream, data, JsonOptions, cancellationToken);
                }

                if (imageContent != null)
                {
                    await using var imageStream = await archive.CreateEntry(ImageEntryName + Path.GetExtension(image.Name)).OpenAsync(cancellationToken);
                    await imageStream.WriteAsync(imageContent, cancellationToken);
                }
            }

            return new PersonalDataFileDto
            {
                Content = stream.ToArray(),
                ContentType = ContentType,
                FileName = $"personal-data-{now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.zip"
            };
        }

        public async Task DeleteAccountAsync(ConfirmPasswordDto dto, CancellationToken cancellationToken = default)
        {
            var user = await GetCurrentUserAsync(cancellationToken);
            var isVerified = await _passwordVerificationManager.VerifyAsync(user, dto.Password);
            if (!isVerified)
            {
                throw new BusinessRuleException(Errors.CurrentPassword);
            }

            if (user.UserName is Entities.Users.AdminUserName or Entities.Users.SupportUserName)
            {
                throw new BusinessRuleException(Errors.AccountCannotBeDeleted);
            }

            await _userRefreshTokenManager.RevokeAllAsync(user.Id);
            List<long> deletedUserRoleIdList;
            Guid? deletedImageFileRecordId;
            await using (var transaction = await _userRepository.BeginTransactionAsync(cancellationToken))
            {
                deletedUserRoleIdList = await _userRoleRepository.BulkDeleteAsync(ur => ur.UserId == user.Id, cancellationToken);
                await _outboxMailRepository.BulkHardDeleteAsync(x => x.ToEmailAddressList.Contains(user.Email), cancellationToken);
                await _notificationRepository.BulkHardDeleteAsync(x => x.UserId == user.Id, cancellationToken);
                deletedImageFileRecordId = await _userRepository.AnonymizeAsync(user.Id, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
                await _userNotificationManager.QueueAsync(user.Id, user.Email, NotificationType.AccountDeleted, [], [], cancellationToken);
                await transaction.CommitAsync(CancellationToken.None);
            }

            if (deletedImageFileRecordId != null)
            {
                _fileStore.Delete(deletedImageFileRecordId.Value);
            }

            await NotifyEntityChangeAsync(nameof(User), user.Id, EntityChangeAction.Deleted);
            await NotifyEntityChangesAsync(nameof(UserRole), deletedUserRoleIdList, EntityChangeAction.Deleted);
        }

        private async Task<User> GetCurrentUserAsync(CancellationToken cancellationToken)
        {
            return await _userRepository.GetAsync(AppSession.UserId.GetValueOrDefault(), cancellationToken) ?? throw new NotFoundException(nameof(User));
        }
#if GEO

        private async Task<GetAddressForViewDto> FindAddressAsync(int addressId, CancellationToken cancellationToken)
        {
            try
            {
                return await _addressManager.GetAsync(addressId, cancellationToken);
            }
            catch (NotFoundException)
            {
                return null;
            }
        }
#endif
    }
}