using System.Threading;
#if GEO
using Boilerplate.Business.Services.Geo;
#endif
using Boilerplate.Business.Services.Identity;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Helpers;
using Boilerplate.WebAPI.Controllers.Geo;
using Boilerplate.WebAPI.Controllers.Identity;
using Boilerplate.WebAPI.Controllers.System;
using NSubstitute;

namespace Boilerplate.Tests.Mocks.Components
{
    public sealed class ControllerMocks
    {
        public ILoginService LoginService { get; } = Substitute.For<ILoginService>();
        public IRegistrationService RegistrationService { get; } = Substitute.For<IRegistrationService>();
        public IPasswordService PasswordService { get; } = Substitute.For<IPasswordService>();
        public IProfileService ProfileService { get; } = Substitute.For<IProfileService>();
        public ITwoFactorService TwoFactorService { get; } = Substitute.For<ITwoFactorService>();
#if GEO
        public ICountryService CountryService { get; } = Substitute.For<ICountryService>();
        public IStateService StateService { get; } = Substitute.For<IStateService>();
        public ICityService CityService { get; } = Substitute.For<ICityService>();
#endif
        public IFileRecordService FileRecordService { get; } = Substitute.For<IFileRecordService>();
        public IEntityHistoryRecordService EntityHistoryRecordService { get; } = Substitute.For<IEntityHistoryRecordService>();
        public IPermissionService PermissionService { get; } = Substitute.For<IPermissionService>();
        public IRolePermissionService RolePermissionService { get; } = Substitute.For<IRolePermissionService>();
        public IRoleService RoleService { get; } = Substitute.For<IRoleService>();
        public IUserRoleService UserRoleService { get; } = Substitute.For<IUserRoleService>();
        public IUserService UserService { get; } = Substitute.For<IUserService>();
        public ISessionService SessionService { get; } = Substitute.For<ISessionService>();
        public IPersonalDataService PersonalDataService { get; } = Substitute.For<IPersonalDataService>();
        public IRememberedDeviceService RememberedDeviceService { get; } = Substitute.For<IRememberedDeviceService>();
        public ILoginHistoryService LoginHistoryService { get; } = Substitute.For<ILoginHistoryService>();
        public IEmailChangeService EmailChangeService { get; } = Substitute.For<IEmailChangeService>();
        public INotificationService NotificationService { get; } = Substitute.For<INotificationService>();
        public INotificationPreferenceService NotificationPreferenceService { get; } = Substitute.For<INotificationPreferenceService>();
#if ANNOUNCEMENTS
        public IAnnouncementService AnnouncementService { get; } = Substitute.For<IAnnouncementService>();
#endif
#if IMPERSONATION
        public IUserImpersonationService UserImpersonationService { get; } = Substitute.For<IUserImpersonationService>();
#endif
        public IApplicationVariableService ApplicationVariableService { get; } = Substitute.For<IApplicationVariableService>();
        public ILocalizationHelper LocalizationHelper { get; } = Substitute.For<ILocalizationHelper>();
        public CancellationToken CancellationToken { get; } = new CancellationTokenSource().Token;

        public AccountController CreateAccountController() => new(LoginService,
            RegistrationService,
            PasswordService,
#if IMPERSONATION
            UserImpersonationService,
#endif
            ProfileService,
            TwoFactorService,
            SessionService,
            PersonalDataService,
            RememberedDeviceService,
            LoginHistoryService,
            EmailChangeService,
            NotificationService,
            NotificationPreferenceService);

#if GEO
        public CountryController CreateCountryController() => new(CountryService);

        public StateController CreateStateController() => new(StateService);

        public CityController CreateCityController() => new(CityService);

#endif
        public FileRecordController CreateFileRecordController() => new(FileRecordService);

        public EntityHistoryRecordController CreateEntityHistoryRecordController() => new(EntityHistoryRecordService);

        public PermissionController CreatePermissionController() => new(PermissionService);

        public RolePermissionController CreateRolePermissionController() => new(RolePermissionService);

        public RoleController CreateRoleController() => new(RoleService);

        public UserRoleController CreateUserRoleController() => new(UserRoleService);

        public UserController CreateUserController() => new(UserService);

        public LocalizationController CreateLocalizationController() => new(LocalizationHelper);

#if ANNOUNCEMENTS
        public AnnouncementController CreateAnnouncementController() => new(AnnouncementService);
#endif

#if IMPERSONATION
        public UserImpersonationController CreateUserImpersonationController() => new(UserImpersonationService);
#endif

        public ApplicationVariableController CreateApplicationVariableController() => new(ApplicationVariableService);
    }
}
