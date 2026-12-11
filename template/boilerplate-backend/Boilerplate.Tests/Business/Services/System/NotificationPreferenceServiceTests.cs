using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Constants;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.NotificationPreferences;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Services.System
{
    [TestClass]
    public sealed class NotificationPreferenceServiceTests
    {
        private ServiceMocks _mocks;
        private NotificationPreferenceService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _service = _mocks.CreateNotificationPreferenceService();
            _mocks.Session.UserId = MockUsers.MemberId;
            _mocks.NotificationPreferenceRepository.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(_mocks.Transaction);
            _mocks.NotificationPreferenceRepository.GetListByUserIdAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(
            [
                new NotificationPreference { Id = 4, UserId = MockUsers.MemberId, Type = NotificationType.NewDeviceLogin, IsInAppEnabled = false, IsEmailEnabled = false }
            ]);
        }

        [TestMethod]
        public async Task GetListAsyncReturnsEveryConfigurableTypeWithTheDefaultsAndTheRequiredEmails()
        {
            var result = await _service.GetListAsync();

            CollectionAssert.AreEqual(NotificationPreferences.ConfigurableTypes.ToArray(), result.Select(x => x.NotificationPreference.Type).ToArray());
            var newDeviceLogin = result.Single(x => x.NotificationPreference.Type == NotificationType.NewDeviceLogin);
            Assert.AreEqual(4, newDeviceLogin.NotificationPreference.Id);
            Assert.IsFalse(newDeviceLogin.NotificationPreference.IsInAppEnabled);
            Assert.IsFalse(newDeviceLogin.NotificationPreference.IsEmailEnabled);
            Assert.IsFalse(newDeviceLogin.IsEmailRequired);
            var passwordChanged = result.Single(x => x.NotificationPreference.Type == NotificationType.PasswordChanged);
            Assert.IsTrue(passwordChanged.NotificationPreference.IsInAppEnabled);
            Assert.IsTrue(passwordChanged.NotificationPreference.IsEmailEnabled);
            Assert.IsTrue(passwordChanged.IsEmailRequired);
            Assert.IsTrue(result.All(x => x.NotificationPreference.UserId == MockUsers.MemberId));
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncUpdatesTheStoredTypesCreatesTheOthersForTheCurrentUserAndKeepsRequiredEmailsOn()
        {
            await _service.CreateOrUpdateAsync(
            [
                new CreateOrUpdateNotificationPreferenceDto { Type = NotificationType.NewDeviceLogin, IsInAppEnabled = true, IsEmailEnabled = false },
                new CreateOrUpdateNotificationPreferenceDto { Type = NotificationType.PasswordChanged, IsInAppEnabled = false, IsEmailEnabled = false }
            ]);

            await _mocks.NotificationPreferenceRepository.Received(1).BulkUpdateAsync(Arg.Is<List<NotificationPreference>>(x =>
                x.Count == 1 && x[0].Id == 4 && x[0].UserId == MockUsers.MemberId && x[0].IsInAppEnabled && !x[0].IsEmailEnabled), Arg.Any<CancellationToken>());
            await _mocks.NotificationPreferenceRepository.Received(1).BulkCreateAsync(Arg.Is<List<NotificationPreference>>(x =>
                x.Count == 1 && x[0].Id == 0 && x[0].UserId == MockUsers.MemberId && x[0].Type == NotificationType.PasswordChanged && !x[0].IsInAppEnabled && x[0].IsEmailEnabled), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncRejectsAnUnknownOrRepeatedType()
        {
            foreach (var dtos in new[]
            {
                new List<CreateOrUpdateNotificationPreferenceDto> { new() { Type = NotificationType.AccountDeleted } },
                new List<CreateOrUpdateNotificationPreferenceDto> { new() { Type = NotificationType.NewDeviceLogin }, new() { Type = NotificationType.NewDeviceLogin } }
            })
            {
                var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.CreateOrUpdateAsync(dtos));

                Assert.AreEqual(Errors.InvalidRequest, exception.MessageKey);
            }

            await _mocks.NotificationPreferenceRepository.DidNotReceiveWithAnyArgs().BulkCreateAsync(default(List<NotificationPreference>));
        }
    }
}