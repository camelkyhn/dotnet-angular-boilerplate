using System;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Web;
using Boilerplate.Storage;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage
{
    [TestClass]
    public sealed class DatabaseContextAuditTests
    {
        private static readonly DateTime GivenTime = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        private AppSession _session;
        private MockTimeProvider _timeProvider;
        private DatabaseContext _context;

        private DateTime Now => _timeProvider.UtcNow.UtcDateTime;

        [TestInitialize]
        public void Initialize()
        {
            _session = MockAppSession.Create();
            _timeProvider = new MockTimeProvider();
            _context = MockDatabase.CreateInMemory(new MockDataSet(), _session, _timeProvider);
        }

        [TestCleanup]
        public void Cleanup()
        {
            _context.Dispose();
        }

        [TestMethod]
        public async Task AnAddedEntityIsStampedWithTheCurrentUserAndTheTimeProvider()
        {
            var role = new Role { Name = "Bard" };
            _context.Roles.Add(role);

            await _context.SaveChangesAsync();

            Assert.AreEqual(Now, role.CreationTime);
            Assert.AreEqual(MockUsers.AdminId, role.CreatorUserId);
        }

        [TestMethod]
        public async Task AnAddedEntityKeepsItsGivenCreationAudit()
        {
            var givenRole = new Role { Name = "Bard", CreationTime = GivenTime, CreatorUserId = MockUsers.MemberId };
            var givenRoleWithoutCreator = new Role { Name = "Druid", CreationTime = GivenTime };
            _context.Roles.AddRange(givenRole, givenRoleWithoutCreator);

            await _context.SaveChangesAsync();

            Assert.AreEqual(GivenTime, givenRole.CreationTime);
            Assert.AreEqual(MockUsers.MemberId, givenRole.CreatorUserId);
            Assert.AreEqual(GivenTime, givenRoleWithoutCreator.CreationTime);
            Assert.IsNull(givenRoleWithoutCreator.CreatorUserId);
        }

        [TestMethod]
        public async Task AModifiedEntityIsStampedWithTheCurrentUser()
        {
            _session.UserId = MockUsers.MemberId;
            var role = await _context.Roles.SingleAsync(x => x.Id == MockRoles.HeroId);
            role.Name = "Champion";

            await _context.SaveChangesAsync();

            Assert.AreEqual(Now, role.LastModificationTime);
            Assert.AreEqual(MockUsers.MemberId, role.LastModifierUserId);
        }

        [TestMethod]
        public async Task AnAnonymousModificationKeepsTheLastModifier()
        {
            _session.UserId = null;
            var user = await _context.Users.SingleAsync(x => x.Id == MockUsers.MemberId);
            user.AccessFailedCount++;

            await _context.SaveChangesAsync();

            Assert.AreEqual(Now, user.LastModificationTime);
            Assert.AreEqual(MockUsers.AdminId, user.LastModifierUserId);
        }

        [TestMethod]
        public async Task AnUnchangedEntityIsNotStamped()
        {
            var role = await _context.Roles.SingleAsync(x => x.Id == MockRoles.HeroId);
            var lastModificationTime = role.LastModificationTime;
            role.Name = MockRoles.HeroName;

            await _context.SaveChangesAsync();

            Assert.AreEqual(lastModificationTime, role.LastModificationTime);
            Assert.AreEqual(EntityState.Unchanged, _context.Entry(role).State);
        }

        [TestMethod]
        public async Task ASoftDeletedEntityIsStampedAsADeletionInsteadOfAModification()
        {
            var role = await _context.Roles.SingleAsync(x => x.Id == MockRoles.HeroId);
            var lastModificationTime = role.LastModificationTime;
            role.IsDeleted = true;

            await _context.SaveChangesAsync();

            Assert.AreEqual(Now, role.DeletionTime);
            Assert.AreEqual(MockUsers.AdminId, role.DeleterUserId);
            Assert.AreEqual(lastModificationTime, role.LastModificationTime);
        }

        [TestMethod]
        public async Task TheHistoryRecordHasTheSameTimeAsTheModificationAudit()
        {
            var user = await _context.Users.SingleAsync(x => x.Id == MockUsers.MemberId);
            user.FirstName = "Mirabel";

            await _context.SaveChangesAsync();

            var record = await _context.EntityHistoryRecords.SingleAsync();
            Assert.AreEqual(Now, record.DateTime);
            Assert.AreEqual(user.LastModificationTime, record.DateTime);
        }

        [TestMethod]
        public async Task TheHistoryRecordHasTheSameTimeAsTheModificationAuditWithTheSystemClock()
        {
            await using var context = MockDatabase.CreateInMemory(new MockDataSet(), _session, TimeProvider.System);
            var user = await context.Users.SingleAsync(x => x.Id == MockUsers.MemberId);
            user.FirstName = "Mirabel";

            await context.SaveChangesAsync();

            var record = await context.EntityHistoryRecords.SingleAsync();
            Assert.AreEqual(user.LastModificationTime, record.DateTime);
        }

        [TestMethod]
        public async Task TheAuditIsAppliedWhenTheHistoryIsDisabled()
        {
            _context.IsHistoryDisabled = true;
            var role = new Role { Name = "Bard" };
            _context.Roles.Add(role);

            await _context.SaveChangesAsync();

            Assert.AreEqual(Now, role.CreationTime);
            var hasEntityHistoryRecords = await _context.EntityHistoryRecords.AnyAsync();
            Assert.IsFalse(hasEntityHistoryRecords);
            Assert.AreEqual(1, _context.Roles.Count(x => x.Name == "Bard"));
        }
    }
}