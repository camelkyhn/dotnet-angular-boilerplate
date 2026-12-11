using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.Identity
{
    [TestClass]
    public sealed class RoleRepositoryTests : InMemoryRepositoryTestBase
    {
        private RoleRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new RoleRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task GetNameListAsyncReturnsTheNamesOfTheGivenRolesInOrder()
        {
            var names = await _repository.GetNameListAsync([MockRoles.MemberId, MockRoles.AdminId, MockRoles.MissingId]);

            CollectionAssert.AreEqual(new List<string> { MockRoles.AdminName, MockRoles.MemberName }, names);
        }

        [TestMethod]
        public async Task IsNameTakenAsyncFindsAnExistingName()
        {
            var isNameTaken = await _repository.IsNameTakenAsync(MockRoles.MemberName, null);
            Assert.IsTrue(isNameTaken);
        }

        [TestMethod]
        public async Task IsNameTakenAsyncIgnoresTheExcludedRole()
        {
            var isNameTaken = await _repository.IsNameTakenAsync(MockRoles.MemberName, MockRoles.MemberId);
            Assert.IsFalse(isNameTaken);
            isNameTaken = await _repository.IsNameTakenAsync(MockRoles.MemberName, MockRoles.AdminId);
            Assert.IsTrue(isNameTaken);
        }

        [TestMethod]
        public async Task IsNameTakenAsyncCountsTheNameOfADeletedRole()
        {
            var isNameTaken = await _repository.IsNameTakenAsync(MockRoles.DeletedName, null);
            Assert.IsTrue(isNameTaken);
        }

        [TestMethod]
        public async Task IsNameTakenAsyncReturnsFalseForANewName()
        {
            var isNameTaken = await _repository.IsNameTakenAsync("Bard", null);
            Assert.IsFalse(isNameTaken);
        }
    }

    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class RoleRepositoryPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private RoleRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new RoleRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheNameCaseInsensitively()
        {
            var roles = await _repository.GetListAsync(new RoleFilterDto { Text = "mEm" });

            Assert.AreEqual(MockRoles.MemberId, roles.Single().Id);
        }

        [TestMethod]
        public async Task GetListAsyncTrimsTheText()
        {
            var roles = await _repository.GetListAsync(new RoleFilterDto { Text = "  mEm " });

            Assert.AreEqual(MockRoles.MemberId, roles.Single().Id);
        }

        [TestMethod]
        public async Task GetListAsyncMatchesThePercentSignLiterally()
        {
            var roles = await _repository.GetListAsync(new RoleFilterDto { Text = "0%" });

            Assert.AreEqual(MockRoles.HeroId, roles.Single().Id);
        }

        [TestMethod]
        public async Task GetListAsyncReturnsNothingForWildcardsAndEscapeCharactersWithoutAMatch()
        {
            foreach (var name in new List<string> { "_", "%%", "\\", "Ad%n" })
            {
                var result = await _repository.GetListAsync(new RoleFilterDto { Text = name });
                Assert.IsEmpty(result, name);
            }
        }
    }
}
