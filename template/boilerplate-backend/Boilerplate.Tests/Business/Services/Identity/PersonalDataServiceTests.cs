using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Linq.Expressions;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Services.Identity
{
    [TestClass]
    public sealed class PersonalDataServiceTests
    {
        private static readonly Guid ImageId = Guid.Parse("0198f2a4-6f1e-7c3a-9b2d-000000000001");

        private ServiceMocks _mocks;
        private MockDataSet _data;
        private PersonalDataService _service;

        private DateTime Now => _mocks.TimeProvider.GetUtcNow().UtcDateTime;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _data = new MockDataSet();
            _service = _mocks.CreatePersonalDataService();
            _mocks.Session.UserId = MockUsers.MemberId;
            _mocks.Session.SessionId = ServiceMocks.SessionId;
            _mocks.UserRepository.GetAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(call => _data.Users.FirstOrDefault(x => x.Id == call.Arg<int>()));
            _mocks.UserRoleRepository.BulkDeleteAsync(Arg.Any<Expression<Func<UserRole, bool>>>(), Arg.Any<CancellationToken>()).Returns(new List<long> { 7 });
        }

        [TestMethod]
        public async Task DownloadAsyncReturnsAZipWithThePersonalDataAndTheProfileImage()
        {
            var user = _data.User(MockUsers.MemberId);
            user.ImageFileRecordId = ImageId;
            _mocks.FileRecordRepository.GetAsync(ImageId, Arg.Any<CancellationToken>()).Returns(new FileRecord { Id = ImageId, Name = "mira.webp", ContentLength = 3 });
            _mocks.FileStore.Files[ImageId] = [1, 2, 3];
            _mocks.UserRoleRepository.GetUserRoleIdListAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(new List<short> { 3 });
            _mocks.RoleRepository.GetNameListAsync(Arg.Is<List<short>>(x => x.SequenceEqual(new short[] { 3 })), Arg.Any<CancellationToken>()).Returns(new List<string> { "Member" });
            _mocks.EntityHistoryRecordRepository.GetListByEntityAsync(nameof(User), "2", Arg.Any<CancellationToken>()).Returns(new List<EntityHistoryRecord>
            {
                new() { DateTime = Now.AddDays(-1), EntityChangeAction = EntityChangeAction.Updated, EntityPropertyChangeDictionary = "{\"FirstName\":{\"OldValue\":\"Mila\",\"NewValue\":\"Mira\"}}" }
            });
            _mocks.UserRefreshTokenManager.GetSessionListAsync(MockUsers.MemberId, ServiceMocks.SessionId, Arg.Any<CancellationToken>()).Returns(new List<SessionDto>
            {
                new() { Id = ServiceMocks.SessionId, UserAgent = "Edge", IpAddress = "203.0.113.7", IsCurrent = true }
            });

            _mocks.UserDeviceRepository.GetListByUserIdAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(new List<UserDevice>
            {
                new() { UserAgent = "Edge", IpAddress = "203.0.113.7", CreationTime = Now.AddDays(-3), LastLoginTime = Now, TwoFactorRememberedUntil = Now.AddDays(30), TokenHash = "secret-hash" }
            });
#if EXTERNAL_LOGIN
            _mocks.UserLoginRepository.GetLoginProviderListAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(new List<string> { "Google" });
#endif
            _mocks.UserLoginAttemptRepository.GetListByUserIdAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(new List<UserLoginAttempt>
            {
                new() { Time = Now, ResultType = UserLoginAttemptResultType.WrongPassword, UserAgent = "Edge", IpAddress = "198.51.100.23", UserId = MockUsers.MemberId }
            });

            var file = await _service.DownloadAsync();

            Assert.AreEqual(PersonalDataService.ContentType, file.ContentType);
            Assert.AreEqual($"personal-data-{Now:yyyy-MM-dd}.zip", file.FileName);
            using var archive = new ZipArchive(new MemoryStream(file.Content));
            CollectionAssert.AreEquivalent(new[] { PersonalDataService.DataEntryName, "profile-image.webp" }, archive.Entries.Select(x => x.FullName).ToList());
            using var imageStream = new MemoryStream();
            await using (var entryStream = await archive.GetEntry("profile-image.webp")!.OpenAsync())
            {
                await entryStream.CopyToAsync(imageStream);
            }

            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, imageStream.ToArray());
            await using var dataStream = await archive.GetEntry(PersonalDataService.DataEntryName)!.OpenAsync();
            var document = await JsonDocument.ParseAsync(dataStream);
            var data = document.RootElement;
            Assert.AreEqual(MockUsers.MemberEmail, data.GetProperty("profile").GetProperty("email").GetString());
            Assert.AreEqual("Member", data.GetProperty("roles")[0].GetString());
#if EXTERNAL_LOGIN
            Assert.AreEqual("Google", data.GetProperty("externalLogins")[0].GetString());
#endif
            Assert.IsTrue(data.GetProperty("sessions")[0].GetProperty("isCurrent").GetBoolean());
            Assert.AreEqual("Updated", data.GetProperty("history")[0].GetProperty("action").GetString());
            Assert.AreEqual("Mira", data.GetProperty("history")[0].GetProperty("changes").GetProperty("FirstName").GetProperty("NewValue").GetString());
#if GEO
            Assert.AreEqual(JsonValueKind.Null, data.GetProperty("address").ValueKind);
#endif
            Assert.IsFalse(data.GetProperty("profile").TryGetProperty("passwordHash", out _));
            var device = data.GetProperty("devices")[0];
            Assert.AreEqual("203.0.113.7", device.GetProperty("ipAddress").GetString());
            Assert.IsFalse(device.TryGetProperty("tokenHash", out _));
            var loginAttempt = data.GetProperty("loginHistory")[0];
            Assert.AreEqual("WrongPassword", loginAttempt.GetProperty("result").GetString());
            Assert.AreEqual("198.51.100.23", loginAttempt.GetProperty("ipAddress").GetString());
            Assert.IsFalse(loginAttempt.TryGetProperty("userId", out _));
        }

        [TestMethod]
        public async Task DownloadAsyncLeavesOutAMissingProfileImage()
        {
            _mocks.EntityHistoryRecordRepository.GetListByEntityAsync(nameof(User), "2", Arg.Any<CancellationToken>()).Returns(new List<EntityHistoryRecord>());

            var file = await _service.DownloadAsync();

            using var archive = new ZipArchive(new MemoryStream(file.Content));
            CollectionAssert.AreEqual(new[] { PersonalDataService.DataEntryName }, archive.Entries.Select(x => x.FullName).ToList());
        }

        [TestMethod]
        public async Task DeleteAccountAsyncAnonymizesTheAccountAndSendsAFinalMail()
        {
            await _service.DeleteAccountAsync(new ConfirmPasswordDto { Password = MockUsers.Password });

            Received.InOrder(() =>
            {
                _mocks.UserRefreshTokenManager.RevokeAllAsync(MockUsers.MemberId, null);
                _mocks.UserRoleRepository.BulkDeleteAsync(Arg.Any<Expression<Func<UserRole, bool>>>(), Arg.Any<CancellationToken>());
                _mocks.OutboxMailRepository.BulkHardDeleteAsync(Arg.Any<Expression<Func<OutboxMail, bool>>>(), Arg.Any<CancellationToken>());
                _mocks.UserRepository.AnonymizeAsync(MockUsers.MemberId, Now, Arg.Any<CancellationToken>());
                _mocks.UserNotificationManager.QueueAsync(MockUsers.MemberId, MockUsers.MemberEmail, NotificationType.AccountDeleted, [], [], Arg.Any<CancellationToken>());
                _mocks.Transaction.CommitAsync(CancellationToken.None);
            });
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(User)), Realtime.Method.EntityChange(nameof(User)), Arg.Is<EntityChangeDto<int>>(x => x.EntityId == MockUsers.MemberId && x.Action == EntityChangeAction.Deleted));
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(UserRole)), Realtime.Method.EntityChange(nameof(UserRole)), Arg.Is<EntityChangeDto<long>>(x => x.EntityId == 7 && x.Action == EntityChangeAction.Deleted));
        }

        [TestMethod]
        public async Task DeleteAccountAsyncDeletesTheStoredProfileImageAfterTheAnonymization()
        {
            _mocks.FileStore.Files[ImageId] = [1, 2, 3];
            _mocks.UserRepository.AnonymizeAsync(MockUsers.MemberId, Now, Arg.Any<CancellationToken>()).Returns(ImageId);

            await _service.DeleteAccountAsync(new ConfirmPasswordDto { Password = MockUsers.Password });

            Assert.IsFalse(_mocks.FileStore.Files.ContainsKey(ImageId));
        }

        [TestMethod]
        public async Task DeleteAccountAsyncFailsForAWrongPasswordAndCountsIt()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.DeleteAccountAsync(new ConfirmPasswordDto { Password = "Wr0ng-password" }));

            Assert.AreEqual(Errors.CurrentPassword, exception.MessageKey);
            await _mocks.UserRepository.Received(1).IncreaseFailedAttemptsAsync(MockUsers.MemberId, Now);
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().AnonymizeAsync(0, default);
            await _mocks.UserRefreshTokenManager.DidNotReceiveWithAnyArgs().RevokeAllAsync(0);
        }

        [TestMethod]
        public async Task DeleteAccountAsyncKeepsTheSeededAccounts()
        {
            _mocks.Session.UserId = MockUsers.AdminId;

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.DeleteAccountAsync(new ConfirmPasswordDto { Password = MockUsers.Password }));

            Assert.AreEqual(Errors.AccountCannotBeDeleted, exception.MessageKey);
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().AnonymizeAsync(0, default);
        }

        [TestMethod]
        public async Task DeleteAccountAsyncFailsWhenTheCurrentUserDoesNotExist()
        {
            _mocks.Session.UserId = MockUsers.MissingId;

            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.DeleteAccountAsync(new ConfirmPasswordDto { Password = MockUsers.Password }));
        }
    }
}