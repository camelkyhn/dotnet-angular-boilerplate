using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Business.Helpers.System;
#if GEO
using Boilerplate.Business.Managers.Geo;
#endif
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Business.Managers.System;
using Boilerplate.Business.Services;
#if GEO
using Boilerplate.Business.Services.Geo;
#endif
using Boilerplate.Business.Services.Identity;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.RolePermissions;
using Boilerplate.Middleware.Dtos.Identity.UserRefreshTokens;
using Boilerplate.Middleware.Dtos.Identity.UserRoles;
#if ANNOUNCEMENTS
using Boilerplate.Middleware.Dtos.System.AnnouncementFileRecords;
#endif
using Boilerplate.Middleware.Dtos.System.NotificationPreferences;
#if GEO
using Boilerplate.Middleware.Entities.Geo;
#endif
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Helpers;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Middleware.Web;
using Boilerplate.Storage.Repositories;
#if GEO
using Boilerplate.Storage.Repositories.Geo;
#endif
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Storage.Stores;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Boilerplate.Tests.Mocks.Components
{
    public sealed class ServiceMocks
    {
        public const string JwtKey = "boilerplate-tests-jwt-signing-key-which-is-long-enough-for-hmac-sha-512-signatures";
        public const string ClientBaseUrl = "https://client.boilerplate.test";
        public const string JwtIssuer = "boilerplate-tests-issuer";
        public const string JwtAudience = "boilerplate-tests-audienceType";
        public const string EmailTokenKey = "boilerplate-tests-email-token-signing-key-which-is-long-enough";
        public const string TwoFactorKey = "boilerplate-tests-two-factor-secret-encryption-key-which-is-long-enough";
        public const string TwoFactorIssuer = "Boilerplate Tests";
        public static readonly TimeSpan TwoFactorLoginTokenLifetime = TimeSpan.FromMinutes(5);
        public const string RefreshTokenCookieName = "Boilerplate.RefreshToken";
        public const string RefreshToken = "refresh-token";
        public static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);
        public static readonly TimeSpan RememberDeviceLifetime = TimeSpan.FromDays(30);
        public static readonly TimeSpan DeviceLifetime = TimeSpan.FromDays(365);
        public const string DeviceCookieName = "Boilerplate.Device";
        public static readonly Guid SessionId = Guid.Parse("0198f2a4-6f1e-7c3a-9b2d-4e5f6a7b8c9d");

        public AppSession Session { get; } = MockAppSession.Create();
        public MockTimeProvider TimeProvider { get; } = new();
        public IRealtimeNotifierService RealtimeNotifier { get; } = Substitute.For<IRealtimeNotifierService>();
        public IPermissionManager PermissionManager { get; } = Substitute.For<IPermissionManager>();
        public ClaimsPrincipal CurrentUser { get; }
        public DefaultHttpContext HttpContext { get; }
        public ILocalizationHelper Localization { get; } = MockLocalization.Create();
        public IOutboxMailManager OutboxMailManager { get; } = Substitute.For<IOutboxMailManager>();
        public IDbContextTransaction Transaction { get; } = Substitute.For<IDbContextTransaction>();

        public IUserRepository UserRepository { get; } = Substitute.For<IUserRepository>();
        public IRoleRepository RoleRepository { get; } = Substitute.For<IRoleRepository>();
        public IPermissionRepository PermissionRepository { get; } = Substitute.For<IPermissionRepository>();
        public IRolePermissionRepository RolePermissionRepository { get; } = Substitute.For<IRolePermissionRepository>();
        public IUserRoleRepository UserRoleRepository { get; } = Substitute.For<IUserRoleRepository>();
#if EXTERNAL_LOGIN
        public IUserLoginRepository UserLoginRepository { get; } = Substitute.For<IUserLoginRepository>();
#endif
#if GEO
        public ICountryRepository CountryRepository { get; } = Substitute.For<ICountryRepository>();
        public IStateRepository StateRepository { get; } = Substitute.For<IStateRepository>();
        public ICityRepository CityRepository { get; } = Substitute.For<ICityRepository>();
        public IRepository<int, Address> AddressRepository { get; } = Substitute.For<IRepository<int, Address>>();
#endif
        public IRepository<Guid, FileRecord> FileRecordRepository { get; } = Substitute.For<IRepository<Guid, FileRecord>>();
        public IEntityHistoryRecordRepository EntityHistoryRecordRepository { get; } = Substitute.For<IEntityHistoryRecordRepository>();
        public IUserRefreshTokenManager UserRefreshTokenManager { get; } = Substitute.For<IUserRefreshTokenManager>();
        public IUserRecoveryCodeRepository UserRecoveryCodeRepository { get; } = Substitute.For<IUserRecoveryCodeRepository>();
        public ITwoFactorManager TwoFactorManager { get; } = Substitute.For<ITwoFactorManager>();
        public IUserNotificationManager UserNotificationManager { get; } = Substitute.For<IUserNotificationManager>();
        public IOutboxMailRepository OutboxMailRepository { get; } = Substitute.For<IOutboxMailRepository>();
        public IUserDeviceManager UserDeviceManager { get; } = Substitute.For<IUserDeviceManager>();
        public IUserDeviceRepository UserDeviceRepository { get; } = Substitute.For<IUserDeviceRepository>();
        public IUserLoginAttemptManager UserLoginAttemptManager { get; } = Substitute.For<IUserLoginAttemptManager>();
#if EXTERNAL_LOGIN
        public IExternalLoginTokenManager ExternalLoginTokenManager { get; } = Substitute.For<IExternalLoginTokenManager>();
        public IExternalLoginManager ExternalLoginManager { get; } = Substitute.For<IExternalLoginManager>();
#endif
        public IUserLoginAttemptRepository UserLoginAttemptRepository { get; } = Substitute.For<IUserLoginAttemptRepository>();
        public INotificationRepository NotificationRepository { get; } = Substitute.For<INotificationRepository>();
        public INotificationManager NotificationManager { get; } = Substitute.For<INotificationManager>();
#if IMPERSONATION
        public IUserImpersonationRepository UserImpersonationRepository { get; } = Substitute.For<IUserImpersonationRepository>();
#endif
        public IApplicationVariableManager ApplicationVariableManager { get; } = Substitute.For<IApplicationVariableManager>();
        public IApplicationVariableRepository ApplicationVariableRepository { get; } = Substitute.For<IApplicationVariableRepository>();
        public ICacheStore CacheStore { get; } = Substitute.For<ICacheStore>();
        public INotificationPreferenceRepository NotificationPreferenceRepository { get; } = Substitute.For<INotificationPreferenceRepository>();
#if ANNOUNCEMENTS
        public IAnnouncementRepository AnnouncementRepository { get; } = Substitute.For<IAnnouncementRepository>();
        public IAnnouncementFileRecordRepository AnnouncementFileRecordRepository { get; } = Substitute.For<IAnnouncementFileRecordRepository>();
        public IAnnouncementContentSanitizer AnnouncementContentSanitizer { get; } = new AnnouncementContentSanitizer();
#endif
        public IImageProcessingHelper ImageProcessingHelper { get; } = new ImageProcessingHelper();

        public MockFileStore FileStore { get; } = new();

        public ServiceContext ServiceContext { get; }

        public ServiceMocks()
        {
            CurrentUser = MockHttpContexts.CreatePrincipal(Session.UserId);
            HttpContext = new DefaultHttpContext { User = CurrentUser };
            UserRefreshTokenManager.IssueAsync(Arg.Any<int>(), Arg.Any<bool>(), Arg.Any<UserRefreshTokenClientDto>(), Arg.Any<CancellationToken>())
                .Returns(call => new IssuedUserRefreshTokenDto { Token = RefreshToken, FamilyId = SessionId, ExpirationTime = TimeProvider.GetUtcNow().UtcDateTime.AddDays(7), IsPersistent = call.ArgAt<bool>(1) });
            UserRepository.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(Transaction);
            ApplicationVariableManager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsRegistrationEnabled, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);
            UserDeviceRepository.GetListByUserIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(new List<UserDevice>());
            UserDeviceRepository.CreateAsync(Arg.Any<UserDevice>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<UserDevice>());
            UserLoginAttemptRepository.GetListByUserIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(new List<UserLoginAttempt>());
            NotificationRepository.GetListByUserIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(new List<Notification>());
            NotificationRepository.CreateAsync(Arg.Any<Notification>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<Notification>());
            NotificationRepository.RunAfterCommitAsync(Arg.Any<Func<Task>>()).Returns(call => call.Arg<Func<Task>>()());
            NotificationManager.GetPreferenceAsync(Arg.Any<int>(), Arg.Any<NotificationType>(), Arg.Any<CancellationToken>())
                .Returns(call => new NotificationPreferenceDto { UserId = call.ArgAt<int>(0), Type = call.ArgAt<NotificationType>(1), IsInAppEnabled = true, IsEmailEnabled = true });
#if ANNOUNCEMENTS
            AnnouncementRepository.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(Transaction);
#endif
#if IMPERSONATION
            UserImpersonationRepository.CreateAsync(Arg.Any<UserImpersonation>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<UserImpersonation>());
#endif
#if ANNOUNCEMENTS
            AnnouncementFileRecordRepository.GetListByAnnouncementIdAsync(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns(new List<GetAnnouncementFileRecordForViewDto>());
            AnnouncementFileRecordRepository.LinkAsync(Arg.Any<long>(), Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<DateTime>(), Arg.Any<int?>(), Arg.Any<CancellationToken>()).Returns(new List<Guid>());
#endif
            RoleRepository.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(Transaction);
            PermissionRepository.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(Transaction);
            RolePermissionRepository.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(Transaction);
            UserRoleRepository.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(Transaction);
            UserRecoveryCodeRepository.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(Transaction);
#if GEO
            CountryRepository.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(Transaction);
            StateRepository.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(Transaction);
            CityRepository.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(Transaction);
#endif
            UserRoleRepository.BulkDeleteAsync(Arg.Any<Expression<Func<UserRole, bool>>>(), Arg.Any<CancellationToken>()).Returns(new List<long>());
            UserRoleRepository.BulkCreateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>()).Returns(new List<UserRole>());
            RolePermissionRepository.BulkDeleteAsync(Arg.Any<Expression<Func<RolePermission, bool>>>(), Arg.Any<CancellationToken>()).Returns(new List<int>());
            RolePermissionRepository.BulkCreateAsync(Arg.Any<List<CreateOrUpdateRolePermissionDto>>(), Arg.Any<CancellationToken>()).Returns(new List<RolePermission>());
            ServiceContext = new ServiceContext(Session, RealtimeNotifier, MockMapper.Create(Session), Localization, new HttpContextAccessor { HttpContext = HttpContext });

        }

        public static AuthorizationOptions CreateAuthorizationOptions() => new()
        {
            Jwt = new AuthorizationJwtOptions { Key = JwtKey, Issuer = JwtIssuer, Audience = JwtAudience, AccessTokenLifetime = AccessTokenLifetime },
            EmailToken = new AuthorizationEmailTokenOptions { Key = EmailTokenKey },
            RefreshToken = new AuthorizationRefreshTokenOptions
            {
                CookieName = RefreshTokenCookieName,
                Lifetime = TimeSpan.FromDays(7),
                MaximumLifetime = TimeSpan.FromDays(30),
                ReuseGracePeriod = TimeSpan.FromSeconds(30)
            },
            TwoFactor = new AuthorizationTwoFactorOptions { Key = TwoFactorKey, Issuer = TwoFactorIssuer, LoginTokenLifetime = TwoFactorLoginTokenLifetime, RememberDeviceLifetime = RememberDeviceLifetime },
            Device = new AuthorizationDeviceOptions { CookieName = DeviceCookieName, Lifetime = DeviceLifetime }
        };

        public UserDeviceManager CreateUserDeviceManager() => new(UserDeviceRepository, UserNotificationManager, Localization, CreateAccountTokenHelper(), new HttpContextAccessor { HttpContext = HttpContext },
            Options.Create(CreateAuthorizationOptions()), Options.Create(new ClientOptions { BaseUrl = ClientBaseUrl + "/" }), TimeProvider);

        public UserLoginAttemptManager CreateLoginAttemptManager() => new(UserLoginAttemptRepository, new HttpContextAccessor { HttpContext = HttpContext }, TimeProvider);

        public AccountTokenHelper CreateAccountTokenHelper() => new(Options.Create(CreateAuthorizationOptions()), TimeProvider);

        public static TwoFactorSecretHelper CreateTwoFactorSecretHelper() => new(Options.Create(CreateAuthorizationOptions()));

        public PasswordVerificationManager CreatePasswordVerificationManager() => new(UserRepository, TimeProvider);

        public TwoFactorService CreateTwoFactorService() => new(ServiceContext, UserRepository, UserRecoveryCodeRepository, CreateTwoFactorSecretHelper(), CreateTwoFactorManager(), CreatePasswordVerificationManager(),
            Options.Create(CreateAuthorizationOptions()), TimeProvider, UserNotificationManager);

        public TwoFactorManager CreateTwoFactorManager() => new(UserRepository, UserRecoveryCodeRepository, CreateTwoFactorSecretHelper(), TimeProvider);

        public RefreshTokenCookieHelper CreateRefreshTokenCookieHelper() => new(Options.Create(CreateAuthorizationOptions()), new HttpContextAccessor { HttpContext = HttpContext });

        public AccessTokenManager CreateAccessTokenManager() => new(Options.Create(CreateAuthorizationOptions()), UserRoleRepository, RolePermissionRepository);

        public AccountMailManager CreateAccountMailManager() => new(OutboxMailManager, CreateAccountTokenHelper(), Localization, Options.Create(new ClientOptions { BaseUrl = ClientBaseUrl + "/" }));

        public LoginService CreateLoginService() => new(ServiceContext,
            UserRepository,
            UserRoleRepository,
            RolePermissionRepository,
            UserDeviceRepository,
            CreateAccountTokenHelper(),
            CreateRefreshTokenCookieHelper(),
            CreateAccessTokenManager(),
            UserRefreshTokenManager,
            CreatePasswordVerificationManager(),
            TwoFactorManager,
            UserNotificationManager,
            UserDeviceManager,
#if IMPERSONATION
            CreateUserImpersonationManager(),
#endif
            ApplicationVariableManager,
#if EXTERNAL_LOGIN
            ExternalLoginTokenManager,
            ExternalLoginManager,
#endif
            UserLoginAttemptManager);

#if EXTERNAL_LOGIN
        public ExternalLoginManager CreateExternalLoginManager() => new(UserRepository, UserLoginRepository, UserRoleRepository, RoleRepository, ApplicationVariableManager, TimeProvider);

#endif
        public RegistrationService CreateRegistrationService() => new(ServiceContext, UserRepository, UserRoleRepository, RoleRepository, CreateAccountTokenHelper(), CreateAccountMailManager(), ApplicationVariableManager);

        public PasswordService CreatePasswordService() => new(ServiceContext, UserRepository, CreateAccountTokenHelper(), CreateRefreshTokenCookieHelper(), CreateAccountMailManager(), UserRefreshTokenManager,
            CreatePasswordVerificationManager(), UserNotificationManager);

        public PermissionService CreatePermissionService() => new(ServiceContext, PermissionRepository, RolePermissionRepository);

        public RolePermissionService CreateRolePermissionService() => new(ServiceContext, RolePermissionRepository, RoleRepository, PermissionRepository);

        public RoleService CreateRoleService() => new(ServiceContext, RoleRepository, RolePermissionRepository, UserRoleRepository);

        public UserRoleService CreateUserRoleService() => new(ServiceContext, UserRoleRepository, UserRepository, RoleRepository);

        public UserService CreateUserService() => new(ServiceContext, UserRepository, UserRoleRepository, UserRefreshTokenManager, UserRecoveryCodeRepository, UserNotificationManager);

#if GEO
        public ProfileService CreateProfileService() => new(ServiceContext, UserRepository, CreateAddressManager(), FileRecordRepository, ImageProcessingHelper, FileStore);
#else
        public ProfileService CreateProfileService() => new(ServiceContext, UserRepository, FileRecordRepository, ImageProcessingHelper, FileStore);
#endif

#if GEO
        public AddressManager CreateAddressManager() => new(AddressRepository, CityRepository, ServiceContext.Mapper);

        public CountryService CreateCountryService() => new(ServiceContext, CountryRepository, StateRepository, CityRepository);

        public StateService CreateStateService() => new(ServiceContext, StateRepository, CountryRepository, CityRepository);

        public CityService CreateCityService() => new(ServiceContext, CityRepository, CountryRepository, StateRepository);

#endif
        public FileRecordService CreateFileRecordService() => new(ServiceContext, FileRecordRepository, FileStore);

        public EntityHistoryRecordService CreateEntityHistoryRecordService() => new(ServiceContext, EntityHistoryRecordRepository, UserRepository, PermissionManager);

        public SessionService CreateSessionService() => new(ServiceContext, UserRefreshTokenManager);

        public RememberedDeviceService CreateRememberedDeviceService() => new(ServiceContext, UserRepository, UserDeviceRepository, UserDeviceManager);

        public LoginHistoryService CreateLoginHistoryService() => new(ServiceContext, UserLoginAttemptRepository);

#if ANNOUNCEMENTS
        public NotificationService CreateNotificationService() => new(ServiceContext, NotificationRepository, AnnouncementFileRecordRepository, TimeProvider);
#else
        public NotificationService CreateNotificationService() => new(ServiceContext, NotificationRepository, TimeProvider);
#endif

        public NotificationPreferenceService CreateNotificationPreferenceService() => new(ServiceContext, NotificationPreferenceRepository, CreateNotificationManager());

        public NotificationManager CreateNotificationManager() => new(NotificationRepository, NotificationPreferenceRepository, RealtimeNotifier, ServiceContext.Mapper, TimeProvider);

        public ApplicationVariableService CreateApplicationVariableService() => new(ServiceContext, ApplicationVariableRepository, CreateApplicationVariableManager());

        public ApplicationVariableManager CreateApplicationVariableManager() => new(ApplicationVariableRepository, CacheStore, ServiceContext.Mapper);

#if ANNOUNCEMENTS
        public AnnouncementService CreateAnnouncementService() => new(ServiceContext, AnnouncementRepository, FileRecordRepository, AnnouncementFileRecordRepository, NotificationRepository, RoleRepository, UserRepository,
            OutboxMailManager, AnnouncementContentSanitizer, ImageProcessingHelper, FileStore, Options.Create(new ClientOptions { BaseUrl = ClientBaseUrl + "/" }), TimeProvider);

#endif
#if IMPERSONATION
        public UserImpersonationService CreateUserImpersonationService() => new(ServiceContext, UserImpersonationRepository, CreateUserImpersonationManager(), UserRepository, UserRefreshTokenManager, CreateAccessTokenManager(), CreateRefreshTokenCookieHelper(), TimeProvider);

        public UserImpersonationManager CreateUserImpersonationManager() => new(UserImpersonationRepository, TimeProvider);
#endif

        public EmailChangeService CreateEmailChangeService() => new(ServiceContext, UserRepository, CreatePasswordVerificationManager(), CreateAccountTokenHelper(), OutboxMailManager, UserNotificationManager,
            UserRefreshTokenManager, Options.Create(new ClientOptions { BaseUrl = ClientBaseUrl + "/" }));

        public PersonalDataService CreatePersonalDataService() => new(ServiceContext,
            UserRepository,
            UserRoleRepository,
            RoleRepository,
            EntityHistoryRecordRepository,
            FileRecordRepository,
            OutboxMailRepository,
#if GEO
            CreateAddressManager(),
#endif
            UserRefreshTokenManager,
            UserDeviceRepository,
            UserLoginAttemptRepository,
#if EXTERNAL_LOGIN
            UserLoginRepository,
#endif
            NotificationRepository,
            CreatePasswordVerificationManager(),
            UserNotificationManager,
            FileStore,
            TimeProvider);

        public UserNotificationManager CreateUserNotificationManager() => new(OutboxMailManager, NotificationManager, Localization, Options.Create(new ClientOptions { BaseUrl = ClientBaseUrl + "/" }));
    }
}
