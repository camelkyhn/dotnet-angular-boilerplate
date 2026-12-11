using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Dtos.Identity.UserRoles;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.Identity
{
    [TestClass]
    public sealed class UserRoleRepositoryTests : InMemoryRepositoryTestBase
    {
        private UserRoleRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new UserRoleRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheUserAndRoleIds()
        {
            var byUser = await _repository.GetListAsync(new UserRoleFilterDto { UserId = MockUsers.AdminId });
            var byRole = await _repository.GetListAsync(new UserRoleFilterDto { RoleId = MockRoles.MemberId });
            var byBoth = await _repository.GetListAsync(new UserRoleFilterDto { UserId = MockUsers.MemberId, RoleId = MockRoles.MemberId });

            CollectionAssert.AreEquivalent(new List<long> { MockUserRoles.AdminAdminId, MockUserRoles.AdminMemberId }, byUser.Select(x => x.Id).ToList());
            CollectionAssert.AreEquivalent(new List<long> { MockUserRoles.AdminMemberId, MockUserRoles.MemberMemberId }, byRole.Select(x => x.Id).ToList());
            Assert.AreEqual(MockUserRoles.MemberMemberId, byBoth.Single().Id);
        }

        [TestMethod]
        public async Task GetListAsyncSkipsTheAssignmentsOfDeletedRoles()
        {
            var userRoles = await _repository.GetListAsync(new UserRoleFilterDto { UserId = MockUsers.MemberId });

            CollectionAssert.AreEqual(new List<long> { MockUserRoles.MemberMemberId }, userRoles.Select(x => x.Id).ToList());
        }

        [TestMethod]
        public void IsExistingToAddFindsAnActiveCombination()
        {
            Assert.IsTrue(_repository.IsExistingToAdd(new CreateOrUpdateUserRoleDto { UserId = MockUsers.AdminId, RoleId = MockRoles.AdminId }));
            Assert.IsFalse(_repository.IsExistingToAdd(new CreateOrUpdateUserRoleDto { UserId = MockUsers.MemberId, RoleId = MockRoles.AdminId }));
        }

        [TestMethod]
        public void IsExistingToAddIgnoresADeletedCombination()
        {
            Assert.IsFalse(_repository.IsExistingToAdd(new CreateOrUpdateUserRoleDto { UserId = MockUsers.LockedId, RoleId = MockRoles.AdminId }));
        }

        [TestMethod]
        public void IsExistingToUpdateIgnoresTheUpdatedRecord()
        {
            Assert.IsFalse(_repository.IsExistingToUpdate(new CreateOrUpdateUserRoleDto { Id = MockUserRoles.AdminAdminId, UserId = MockUsers.AdminId, RoleId = MockRoles.AdminId }));
            Assert.IsTrue(_repository.IsExistingToUpdate(new CreateOrUpdateUserRoleDto { Id = MockUserRoles.AdminMemberId, UserId = MockUsers.AdminId, RoleId = MockRoles.AdminId }));
        }

        [TestMethod]
        public async Task FilterNotExistingForCreateAsyncDropsTheExistingAndDuplicatedCombinations()
        {
            var dtos = await _repository.FilterNotExistingForCreateAsync(new List<CreateOrUpdateUserRoleDto>
            {
                new() { UserId = MockUsers.AdminId, RoleId = MockRoles.AdminId },
                new() { UserId = MockUsers.MemberId, RoleId = MockRoles.AdminId },
                new() { UserId = MockUsers.MemberId, RoleId = MockRoles.AdminId },
                new() { UserId = MockUsers.LockedId, RoleId = MockRoles.AdminId }
            }, CancellationToken.None);

            CollectionAssert.AreEqual(new List<int> { MockUsers.MemberId, MockUsers.LockedId }, dtos.Select(x => x.UserId).ToList());
        }

        [TestMethod]
        public async Task FilterNotExistingForUpdateAsyncDropsTheCombinationsOfOtherRecordsAndDuplicates()
        {
            var dtos = await _repository.FilterNotExistingForUpdateAsync(new List<CreateOrUpdateUserRoleDto>
            {
                new() { Id = MockUserRoles.AdminAdminId, UserId = MockUsers.AdminId, RoleId = MockRoles.AdminId },
                new() { Id = MockUserRoles.AdminMemberId, UserId = MockUsers.AdminId, RoleId = MockRoles.AdminId },
                new() { Id = MockUserRoles.MemberMemberId, UserId = MockUsers.MemberId, RoleId = MockRoles.HeroId },
                new() { Id = MockUserRoles.MissingId, UserId = MockUsers.MemberId, RoleId = MockRoles.HeroId }
            });

            CollectionAssert.AreEqual(new List<long?> { MockUserRoles.AdminAdminId, MockUserRoles.MemberMemberId }, dtos.Select(x => x.Id).ToList());
        }

        [TestMethod]
        public async Task GetUserRoleIdListAsyncReturnsTheActiveRolesOfTheUser()
        {
            var userRoleIdList = await _repository.GetUserRoleIdListAsync(MockUsers.AdminId);
            CollectionAssert.AreEquivalent(new List<short> { MockRoles.AdminId, MockRoles.MemberId }, userRoleIdList);
            userRoleIdList = await _repository.GetUserRoleIdListAsync(MockUsers.MemberId);
            CollectionAssert.AreEqual(new List<short> { MockRoles.MemberId }, userRoleIdList);
            userRoleIdList = await _repository.GetUserRoleIdListAsync(MockUsers.LockedId);
            Assert.IsEmpty(userRoleIdList);
        }
    }

    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class UserRoleRepositoryPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private UserRoleRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new UserRoleRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task GetListAsyncCombinesTheTextWithTheRoleId()
        {
            var userRoles = await _repository.GetListAsync(new UserRoleFilterDto { Text = "ADMIN@", RoleId = MockRoles.MemberId });

            Assert.AreEqual(MockUserRoles.AdminMemberId, userRoles.Single().Id);
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheTextCaseInsensitively()
        {
            var byUser = await _repository.GetListAsync(new UserRoleFilterDto { Text = "admin USER" });
            var byEmail = await _repository.GetListAsync(new UserRoleFilterDto { Text = "MIRA_MEMBER@" });
            var byRole = await _repository.GetListAsync(new UserRoleFilterDto { Text = "MEMber" });

            CollectionAssert.AreEquivalent(new List<long> { MockUserRoles.AdminAdminId, MockUserRoles.AdminMemberId }, byUser.Select(x => x.Id).ToList());
            CollectionAssert.AreEqual(new List<long> { MockUserRoles.MemberMemberId }, byEmail.Select(x => x.Id).ToList());
            CollectionAssert.AreEquivalent(new List<long> { MockUserRoles.AdminMemberId, MockUserRoles.MemberMemberId }, byRole.Select(x => x.Id).ToList());
        }

        [TestMethod]
        public async Task GetListAsyncTrimsTheTextAndIgnoresAWhitespaceText()
        {
            var trimmed = await _repository.GetListAsync(new UserRoleFilterDto { Text = " MIRA_MEMBER@ " });
            var whitespace = await _repository.GetListAsync(new UserRoleFilterDto { Text = "  " });
            var all = await _repository.GetListAsync(new UserRoleFilterDto());

            CollectionAssert.AreEqual(new List<long> { MockUserRoles.MemberMemberId }, trimmed.Select(x => x.Id).ToList());
            CollectionAssert.AreEquivalent(all.Select(x => x.Id).ToList(), whitespace.Select(x => x.Id).ToList());
        }

        [TestMethod]
        public async Task GetListAsyncMatchesWildcardsLiterally()
        {
            var userRoles = await _repository.GetListAsync(new UserRoleFilterDto { Text = "_" });

            CollectionAssert.AreEqual(new List<long> { MockUserRoles.MemberMemberId }, userRoles.Select(x => x.Id).ToList());
            var result = await _repository.GetListAsync(new UserRoleFilterDto { Text = "%" });
            Assert.IsEmpty(result);
        }
    }
}
