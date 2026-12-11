using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.Identity.Permissions;
using Boilerplate.Middleware.Dtos.Identity.RolePermissions;
using Boilerplate.Middleware.Dtos.Identity.Roles;
#if IMPERSONATION
using Boilerplate.Middleware.Dtos.Identity.UserImpersonations;
#endif
using Boilerplate.Middleware.Dtos.Identity.UserLoginAttempts;
using Boilerplate.Middleware.Dtos.Identity.UserRoles;
using Boilerplate.Middleware.Dtos.Identity.Users;
using Boilerplate.Middleware.Entities.Identity;

namespace Boilerplate.Middleware.Mapping.Profiles
{
    public sealed class IdentityMappingProfile : MappingProfile
    {
        public IdentityMappingProfile()
        {
            CreateMap<Permission, PermissionDto>();
            CreateMap<CreateOrUpdatePermissionDto, Permission>(MemberValidation.Source);
            CreateMap<Permission, GetPermissionForViewDto>()
                .ForMember(d => d.Permission, s => s)
                .ForAuditors();

            CreateMap<Role, RoleDto>();
            CreateMap<CreateOrUpdateRoleDto, Role>(MemberValidation.Source);
            CreateMap<Role, GetRoleForViewDto>()
                .ForMember(d => d.Role, s => s)
                .ForAuditors();

            CreateMap<RolePermission, RolePermissionDto>();
            CreateMap<CreateOrUpdateRolePermissionDto, RolePermission>(MemberValidation.Source);
            CreateMap<RolePermission, GetRolePermissionForViewDto>()
                .ForMember(d => d.RolePermission, s => s)
                .ForMember(d => d.RoleName, s => s.Role.Name)
                .ForMember(d => d.PermissionName, s => s.Permission.Name)
                .ForAuditors();

            CreateMap<User, UserDto>();
            CreateMap<CreateOrUpdateUserDto, User>(MemberValidation.Source)
                .IgnoreSource(s => s.Password)
                .IgnoreSource(s => s.IsLockoutCleared)
                .IgnoreSource(s => s.IsTwoFactorCleared);
            CreateMap<User, GetUserForViewDto>()
                .ForMember(d => d.User, s => s)
                .ForAuditors();
            CreateMap<User, ProfileDto>()
#if GEO
                .ForMember(d => d.FullName, s => s.FirstName + " " + s.LastName)
                .Ignore(d => d.Address);
#else
                .ForMember(d => d.FullName, s => s.FirstName + " " + s.LastName);
#endif

            CreateMap<UserRole, UserRoleDto>();
            CreateMap<CreateOrUpdateUserRoleDto, UserRole>(MemberValidation.Source);
            CreateMap<UserRole, GetUserRoleForViewDto>()
                .ForMember(d => d.UserRole, s => s)
                .ForMember(d => d.UserFirstName, s => s.User.FirstName)
                .ForMember(d => d.UserLastName, s => s.User.LastName)
                .ForMember(d => d.UserName, s => s.User.UserName)
                .ForMember(d => d.UserEmail, s => s.User.Email)
                .ForMember(d => d.UserImageFileRecordId, s => s.User.ImageFileRecordId)
                .ForMember(d => d.RoleName, s => s.Role.Name)
                .ForAuditors();

            CreateMap<UserLoginAttempt, UserLoginAttemptDto>();

#if IMPERSONATION
            CreateMap<UserImpersonation, UserImpersonationDto>();
            CreateMap<UserImpersonation, GetUserImpersonationForViewDto>()
                .ForMember(d => d.UserImpersonation, s => s)
                .ForMember(d => d.UserFirstName, s => s.User.FirstName)
                .ForMember(d => d.UserLastName, s => s.User.LastName)
                .ForMember(d => d.UserName, s => s.User.UserName)
                .ForMember(d => d.UserEmail, s => s.User.Email)
                .ForMember(d => d.UserImageFileRecordId, s => s.User.ImageFileRecordId)
                .ForMember(d => d.ImpersonatorUserFirstName, s => s.ImpersonatorUser.FirstName)
                .ForMember(d => d.ImpersonatorUserLastName, s => s.ImpersonatorUser.LastName)
                .ForMember(d => d.ImpersonatorUserName, s => s.ImpersonatorUser.UserName)
                .ForMember(d => d.ImpersonatorUserEmail, s => s.ImpersonatorUser.Email)
                .ForMember(d => d.ImpersonatorUserImageFileRecordId, s => s.ImpersonatorUser.ImageFileRecordId)
                .Ignore(d => d.IsActive);
#endif
        }
    }
}