using System;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.Identity
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class UserLoginAttemptRepositoryPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private static readonly DateTime Now = new(2026, 10, 27, 10, 0, 0, DateTimeKind.Utc);

        private UserLoginAttemptRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new UserLoginAttemptRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task GetListAsyncReturnsTheNewestAttemptsOfTheUserWithTheResultType()
        {
            Context.UserLoginAttempts.AddRange(
                LoginAttempt(MockUsers.MemberId, UserLoginAttemptResultType.Succeeded, Now),
                LoginAttempt(MockUsers.MemberId, UserLoginAttemptResultType.WrongPassword, Now.AddMinutes(1)),
                LoginAttempt(MockUsers.MemberId, UserLoginAttemptResultType.WrongPassword, Now.AddMinutes(2)),
                LoginAttempt(MockUsers.AdminId, UserLoginAttemptResultType.WrongPassword, Now.AddMinutes(3)));
            await Context.SaveChangesAsync();

            var all = await _repository.GetListAsync(new UserLoginAttemptFilterDto { UserId = MockUsers.MemberId });
            var wrongPasswords = await _repository.GetListAsync(new UserLoginAttemptFilterDto { UserId = MockUsers.MemberId, ResultType = UserLoginAttemptResultType.WrongPassword });

            CollectionAssert.AreEqual(new[] { Now.AddMinutes(2), Now.AddMinutes(1), Now }, all.Select(x => x.Time).ToArray());
            CollectionAssert.AreEqual(new[] { Now.AddMinutes(2), Now.AddMinutes(1) }, wrongPasswords.Select(x => x.Time).ToArray());
        }

        private static UserLoginAttempt LoginAttempt(int userId, UserLoginAttemptResultType resultType, DateTime time)
        {
            return new UserLoginAttempt { UserId = userId, Time = time, ResultType = resultType, UserAgent = "Edge", IpAddress = "203.0.113.7" };
        }
    }
}