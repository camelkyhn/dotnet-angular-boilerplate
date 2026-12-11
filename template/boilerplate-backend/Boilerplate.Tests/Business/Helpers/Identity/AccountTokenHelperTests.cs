using System;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Business.Helpers.Identity
{
    [TestClass]
    public sealed class AccountTokenHelperTests
    {
        private MockTimeProvider _timeProvider;
        private AccountTokenHelper _helper;
        private User _user;

        [TestInitialize]
        public void Initialize()
        {
            _timeProvider = new MockTimeProvider();
            _helper = new AccountTokenHelper(Options.Create(ServiceMocks.CreateAuthorizationOptions()), _timeProvider);
            _user = new User { Id = MockUsers.MemberId, SecurityStamp = MockUsers.SecurityStamp(MockUsers.MemberId) };
        }

        [TestMethod]
        [DataRow(AccountTokenPurposeType.ConfirmEmail)]
        [DataRow(AccountTokenPurposeType.ResetPassword)]
        [DataRow(AccountTokenPurposeType.TwoFactorLogin)]
        public void AGeneratedTokenIsValidForItsUserAndPurpose(AccountTokenPurposeType purposeType)
        {
            Assert.IsTrue(_helper.IsValid(_helper.Generate(_user, purposeType), _user, purposeType));
        }

        [TestMethod]
        public void ATokenIsSafeInALinkAndDoesNotContainTheSecurityStamp()
        {
            var token = _helper.Generate(_user, AccountTokenPurposeType.ResetPassword);

            Assert.AreEqual(token, Uri.EscapeDataString(token));
            Assert.IsFalse(new JwtSecurityTokenHandler().ReadJwtToken(token).Payload.SerializeToJson().Contains(_user.SecurityStamp, StringComparison.Ordinal));
        }

        [TestMethod]
        public void ALoginReportTokenCarriesTheSessionAndTheDeviceForSevenDays()
        {
            var token = _helper.GenerateLoginReport(_user, Guid.Parse("0198f2a4-6f1e-7c3a-9b2d-4e5f6a7b8c9d"), 42);

            var report = _helper.GetLoginReport(token);

            Assert.AreEqual(_user.Id, report.UserId);
            Assert.AreEqual(Guid.Parse("0198f2a4-6f1e-7c3a-9b2d-4e5f6a7b8c9d"), report.SessionId);
            Assert.AreEqual(42, report.DeviceId);
            Assert.IsTrue(_helper.IsValid(token, _user, AccountTokenPurposeType.ReportLogin));
            Assert.IsFalse(_helper.IsValid(token, _user, AccountTokenPurposeType.ResetPassword));
            Assert.IsNull(_helper.GetLoginReport(_helper.Generate(_user, AccountTokenPurposeType.ResetPassword)));

            _timeProvider.UtcNow += AccountTokenHelper.ReportLoginLifetime - TimeSpan.FromSeconds(1);
            Assert.IsTrue(_helper.IsValid(token, _user, AccountTokenPurposeType.ReportLogin));

            _timeProvider.UtcNow += TimeSpan.FromSeconds(1);
            Assert.IsFalse(_helper.IsValid(token, _user, AccountTokenPurposeType.ReportLogin));
            Assert.IsNull(_helper.GetLoginReport(token));
        }

        [TestMethod]
        public void AnEmailChangeTokenCarriesTheNewAddressForOneDay()
        {
            var token = _helper.GenerateEmailChange(_user, "mira_new@boilerplate.test");

            var request = _helper.GetEmailChange(token);

            Assert.AreEqual(_user.Id, request.UserId);
            Assert.AreEqual("mira_new@boilerplate.test", request.NewEmail);
            Assert.IsTrue(_helper.IsValid(token, _user, AccountTokenPurposeType.ChangeEmail));
            Assert.IsNull(_helper.GetEmailChange(_helper.Generate(_user, AccountTokenPurposeType.ConfirmEmail)));

            _timeProvider.UtcNow += AccountTokenHelper.Lifetime;
            Assert.IsNull(_helper.GetEmailChange(token));
        }

        [TestMethod]
        public void ATokenIsNotValidForTheOtherPurpose()
        {
            Assert.IsFalse(_helper.IsValid(_helper.Generate(_user, AccountTokenPurposeType.ConfirmEmail), _user, AccountTokenPurposeType.ResetPassword));
            Assert.IsFalse(_helper.IsValid(_helper.Generate(_user, AccountTokenPurposeType.ResetPassword), _user, AccountTokenPurposeType.ConfirmEmail));
        }

        [TestMethod]
        public void ATokenIsNotValidForAnotherUser()
        {
            var token = _helper.Generate(_user, AccountTokenPurposeType.ResetPassword);
            var otherUser = new User { Id = MockUsers.AdminId, SecurityStamp = _user.SecurityStamp };

            Assert.IsFalse(_helper.IsValid(token, otherUser, AccountTokenPurposeType.ResetPassword));
        }

        [TestMethod]
        public void ATokenIsNotValidAfterTheSecurityStampChanges()
        {
            var token = _helper.Generate(_user, AccountTokenPurposeType.ResetPassword);
            _user.SecurityStamp = Guid.NewGuid().ToString();

            Assert.IsFalse(_helper.IsValid(token, _user, AccountTokenPurposeType.ResetPassword));
        }

        [TestMethod]
        public void ATokenIsValidForOneDayOnly()
        {
            var token = _helper.Generate(_user, AccountTokenPurposeType.ResetPassword);

            _timeProvider.UtcNow += AccountTokenHelper.Lifetime - TimeSpan.FromSeconds(1);
            Assert.IsTrue(_helper.IsValid(token, _user, AccountTokenPurposeType.ResetPassword));

            _timeProvider.UtcNow += TimeSpan.FromSeconds(1);
            Assert.IsFalse(_helper.IsValid(token, _user, AccountTokenPurposeType.ResetPassword));
        }

        [TestMethod]
        public void ATwoFactorLoginTokenIsValidForItsShortLifetimeOnly()
        {
            var token = _helper.Generate(_user, AccountTokenPurposeType.TwoFactorLogin);

            _timeProvider.UtcNow += ServiceMocks.TwoFactorLoginTokenLifetime - TimeSpan.FromSeconds(1);
            Assert.IsTrue(_helper.IsValid(token, _user, AccountTokenPurposeType.TwoFactorLogin));

            _timeProvider.UtcNow += TimeSpan.FromSeconds(1);
            Assert.IsFalse(_helper.IsValid(token, _user, AccountTokenPurposeType.TwoFactorLogin));
            Assert.IsNull(_helper.GetUserId(token, AccountTokenPurposeType.TwoFactorLogin));
        }

        [TestMethod]
        public void GetUserIdReadsTheUserOfAValidTokenWithTheGivenPurposeOnly()
        {
            var token = _helper.Generate(_user, AccountTokenPurposeType.TwoFactorLogin);

            Assert.AreEqual(MockUsers.MemberId, _helper.GetUserId(token, AccountTokenPurposeType.TwoFactorLogin));
            Assert.IsNull(_helper.GetUserId(token, AccountTokenPurposeType.ResetPassword));
            Assert.IsNull(_helper.GetUserId(_helper.Generate(_user, AccountTokenPurposeType.ResetPassword), AccountTokenPurposeType.TwoFactorLogin));
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("not-a-token")]
        [DataRow("a.b.c")]
        public void GetUserIdReturnsNothingForAMalformedToken(string token)
        {
            Assert.IsNull(_helper.GetUserId(token, AccountTokenPurposeType.TwoFactorLogin));
        }

        [TestMethod]
        public void ATokenIsNotValidBeforeItIsIssued()
        {
            var token = _helper.Generate(_user, AccountTokenPurposeType.ResetPassword);

            _timeProvider.UtcNow -= TimeSpan.FromMinutes(1);

            Assert.IsFalse(_helper.IsValid(token, _user, AccountTokenPurposeType.ResetPassword));
        }

        [TestMethod]
        public void ATokenSignedWithAnotherKeyIsNotValid()
        {
            var options = ServiceMocks.CreateAuthorizationOptions();
            options.EmailToken.Key = new string('x', 64);
            var otherService = new AccountTokenHelper(Options.Create(options), _timeProvider);

            Assert.IsFalse(_helper.IsValid(otherService.Generate(_user, AccountTokenPurposeType.ResetPassword), _user, AccountTokenPurposeType.ResetPassword));
        }

        [TestMethod]
        public void ATamperedTokenIsNotValid()
        {
            var parts = _helper.Generate(_user, AccountTokenPurposeType.ResetPassword).Split('.');
            var payload = Base64UrlEncoder.Decode(parts[1]).Replace($"\"Id\":\"{MockUsers.MemberId}\"", $"\"Id\":\"{MockUsers.AdminId}\"", StringComparison.Ordinal);
            var admin = new User { Id = MockUsers.AdminId, SecurityStamp = _user.SecurityStamp };

            Assert.IsFalse(_helper.IsValid($"{parts[0]}.{Base64UrlEncoder.Encode(payload)}.{parts[2]}", admin, AccountTokenPurposeType.ResetPassword));
        }

        [TestMethod]
        public void ALoginTokenIsNotValid()
        {
            var options = ServiceMocks.CreateAuthorizationOptions();
            var loginToken = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = options.Jwt.Issuer,
                Expires = _timeProvider.UtcNow.UtcDateTime.AddHours(1),
                NotBefore = _timeProvider.UtcNow.UtcDateTime,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Jwt.Key)), SecurityAlgorithms.HmacSha512Signature)
            }));

            Assert.IsFalse(_helper.IsValid(loginToken, _user, AccountTokenPurposeType.ResetPassword));
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("not-a-token")]
        [DataRow("a.b.c")]
        public void AMalformedTokenIsNotValid(string token)
        {
            Assert.IsFalse(_helper.IsValid(token, _user, AccountTokenPurposeType.ResetPassword));
        }

        [TestMethod]
        public void AShortKeyIsRejected()
        {
            var options = ServiceMocks.CreateAuthorizationOptions();
            options.EmailToken.Key = "short";

            Assert.ThrowsExactly<InvalidOperationException>(() => new AccountTokenHelper(Options.Create(options), _timeProvider).Generate(_user, AccountTokenPurposeType.ResetPassword));
        }
    }
}