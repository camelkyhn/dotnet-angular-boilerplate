using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.System
{
    [TestClass]
    public sealed class NotificationPreferenceRepositoryTests : InMemoryRepositoryTestBase
    {
        private NotificationPreferenceRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new NotificationPreferenceRepository(Context, MockMapper.Create(Session));
            Context.NotificationPreferences.AddRange(
                new NotificationPreference { Id = 1, UserId = MockUsers.MemberId, Type = NotificationType.NewDeviceLogin, IsInAppEnabled = true },
                new NotificationPreference { Id = 2, UserId = MockUsers.MemberId, Type = NotificationType.PasswordChanged, IsEmailEnabled = true },
#if ANNOUNCEMENTS
                new NotificationPreference { Id = 3, UserId = MockUsers.AdminId, Type = NotificationType.PasswordChanged, IsInAppEnabled = true, IsEmailEnabled = true },
                new NotificationPreference { Id = 4, UserId = MockUsers.MemberId, Type = NotificationType.Announcement });
#else
                new NotificationPreference { Id = 3, UserId = MockUsers.AdminId, Type = NotificationType.PasswordChanged, IsInAppEnabled = true, IsEmailEnabled = true });
#endif
            Context.SaveChanges();
            Context.ChangeTracker.Clear();
        }

        [TestMethod]
        public async Task GetListByUserIdAsyncReturnsOnlyThePreferencesOfTheUserOrderedByType()
        {
            var preferences = await _repository.GetListByUserIdAsync(MockUsers.MemberId);

#if ANNOUNCEMENTS
            CollectionAssert.AreEqual(new List<NotificationType> { NotificationType.PasswordChanged, NotificationType.NewDeviceLogin, NotificationType.Announcement }, preferences.Select(x => x.Type).ToList());
#else
            CollectionAssert.AreEqual(new List<NotificationType> { NotificationType.PasswordChanged, NotificationType.NewDeviceLogin }, preferences.Select(x => x.Type).ToList());
#endif
            Assert.IsTrue(preferences.All(x => x.UserId == MockUsers.MemberId));
        }

        [TestMethod]
        public async Task GetListByUserIdAsyncDoesNotTrackThePreferences()
        {
            await _repository.GetListByUserIdAsync(MockUsers.MemberId);

            Assert.IsEmpty(Context.ChangeTracker.Entries());
        }

        [TestMethod]
        public async Task GetListByUserIdAsyncReturnsNothingForAUserWithoutPreferences()
        {
            var result = await _repository.GetListByUserIdAsync(MockUsers.UnconfirmedId);
            Assert.IsEmpty(result);
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheUserAndTheType()
        {
            var byUser = await _repository.GetListAsync(new NotificationPreferenceFilterDto { UserId = MockUsers.MemberId, IsAllData = true });
            var byType = await _repository.GetListAsync(new NotificationPreferenceFilterDto { Type = NotificationType.PasswordChanged, IsAllData = true });
            var byBoth = await _repository.GetListAsync(new NotificationPreferenceFilterDto { UserId = MockUsers.AdminId, Type = NotificationType.PasswordChanged, IsAllData = true });

#if ANNOUNCEMENTS
            CollectionAssert.AreEquivalent(new List<int> { 1, 2, 4 }, byUser.Select(x => x.Id).ToList());
#else
            CollectionAssert.AreEquivalent(new List<int> { 1, 2 }, byUser.Select(x => x.Id).ToList());
#endif
            CollectionAssert.AreEquivalent(new List<int> { 2, 3 }, byType.Select(x => x.Id).ToList());
            Assert.AreEqual(3, byBoth.Single().Id);
        }
    }
}