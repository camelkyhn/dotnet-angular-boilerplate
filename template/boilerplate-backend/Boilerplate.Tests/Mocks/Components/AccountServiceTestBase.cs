using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.IdentityModel.Tokens;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Mocks.Components
{
    public abstract class AccountServiceTestBase
    {
        protected const string NewPassword = "N3w-Passw0rd";
#if IMPERSONATION
        protected static readonly Guid ImpersonationSessionId = Guid.Parse("0198f2a4-6f1e-7c3a-9b2d-4e5f6a7b8c9e");
#endif

        protected ServiceMocks Mocks { get; private set; }
        protected MockDataSet Data { get; private set; }

        [TestInitialize]
        public void InitializeAccount()
        {
            Mocks = new ServiceMocks();
            Data = new MockDataSet();
            Mocks.UserRepository.GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call => Data.Users.FirstOrDefault(x => !x.IsDeleted && string.Equals(x.Email, call.Arg<string>(), StringComparison.OrdinalIgnoreCase)));
            Mocks.UserRepository.FirstOrDefaultAsync(Arg.Any<Expression<Func<User, bool>>>(), Arg.Any<CancellationToken>()).Returns(MockProjections.FirstMatch(Data.Users));
            Mocks.UserRepository.GetAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(call => Data.Users.FirstOrDefault(x => x.Id == call.Arg<int>()));
            Mocks.RoleRepository.FirstOrDefaultAsync(Arg.Any<Expression<Func<Role, bool>>>(), Arg.Any<CancellationToken>()).Returns(MockProjections.FirstMatch(Data.Roles));
            Mocks.UserRoleRepository.GetUserRoleIdListAsync(MockUsers.AdminId, Arg.Any<CancellationToken>()).Returns([MockRoles.AdminId, MockRoles.MemberId]);
            Mocks.RolePermissionRepository.GetRolePermissionListAsync(Arg.Is<List<short>>(x => x.Contains(MockRoles.AdminId)), Arg.Any<CancellationToken>()).Returns([Permissions.IdentityRoleGet, Permissions.IdentityRoleGetList]);
            Mocks.UserRepository.RegisterAsync(Arg.Any<RegisterDto>(), Arg.Any<CancellationToken>()).Returns(call => new User { Id = 50, Email = call.Arg<RegisterDto>().Email, SecurityStamp = MockUsers.SecurityStamp(50) });
        }

        protected static RegisterDto CreateRegisterDto()
        {
            return new RegisterDto
            {
                FirstName = "Bilbo",
                LastName = "Baggins",
                UserName = "bilbo",
                Email = "bilbo@boilerplate.test",
                Password = NewPassword,
                ConfirmPassword = NewPassword
            };
        }

        protected DateTime Now => Mocks.TimeProvider.GetUtcNow().UtcDateTime;

        protected string Token(User user, AccountTokenPurposeType purposeType) => Mocks.CreateAccountTokenHelper().Generate(user, purposeType);

        protected User EnableTwoFactor(int userId)
        {
            var user = Data.User(userId);
            user.IsTwoFactorEnabled = true;
            user.TwoFactorSecret = "protected-secret";
            return user;
        }

        protected void AllowAnyPermissionList() => Mocks.RolePermissionRepository.GetRolePermissionListAsync(Arg.Any<List<short>>(), Arg.Any<CancellationToken>()).Returns(new List<string>());

        protected void SetRefreshTokenCookie(string token) => Mocks.HttpContext.Request.Headers.Cookie = $"{ServiceMocks.RefreshTokenCookieName}={token}";

        protected string SetCookie() => Mocks.HttpContext.Response.Headers.SetCookie.ToString();

        protected async Task AssertMailQueuedAsync(string email, string subject, string callbackUrl, string messageKey)
        {
            await Mocks.OutboxMailManager.Received(1).QueueAsync(Arg.Is<MailDto>(x =>
                x.ToEmailAddressList.SequenceEqual(new[] { email })
                && x.Subject == subject
                && x.Message == MockLocalization.Format(messageKey, callbackUrl)
                && !x.IsBodyPlainText));
        }

        protected static JwtSecurityToken ValidateToken(string accessToken)
        {
            new JwtSecurityTokenHandler().ValidateToken(accessToken, new TokenValidationParameters
            {
                ValidIssuer = ServiceMocks.JwtIssuer,
                ValidAudience = ServiceMocks.JwtAudience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ServiceMocks.JwtKey))
            }, out var validatedToken);
            return (JwtSecurityToken)validatedToken;
        }
    }
}