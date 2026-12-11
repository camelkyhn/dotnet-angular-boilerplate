using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.UserRoles;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Boilerplate.Tests.Business.Services.Identity
{
    [TestClass]
    public sealed class UserRoleServiceTests
    {
        private ServiceMocks _mocks;
        private MockDataSet _data;
        private UserRoleService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _data = new MockDataSet().LinkNavigations();
            _service = _mocks.CreateUserRoleService();
            _mocks.RoleRepository.GetNotExistingIdListAsync(Arg.Any<List<short>>(), Arg.Any<CancellationToken>()).Returns(new List<short>());
            _mocks.UserRepository.GetNotExistingIdListAsync(Arg.Any<List<int>>(), Arg.Any<CancellationToken>()).Returns(new List<int>());
            _mocks.UserRoleRepository.FilterNotExistingForCreateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<List<CreateOrUpdateUserRoleDto>>());
        }

        [TestMethod]
        public async Task GetUserRoleForViewAsyncReturnsTheUserAndRoleNames()
        {
            _mocks.UserRoleRepository.GetAsSelectedAsync(MockUserRoles.MemberMemberId, Arg.Any<Expression<Func<UserRole, GetUserRoleForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(MockProjections.Project<UserRole, GetUserRoleForViewDto>(_data.UserRole(MockUserRoles.MemberMemberId)));

            var result = await _service.GetAsync(MockUserRoles.MemberMemberId);

            Assert.AreEqual(MockUsers.MemberId, result.UserRole.UserId);
            Assert.AreEqual("Mira", result.UserFirstName);
            Assert.AreEqual("Member", result.UserLastName);
            Assert.AreEqual("mira", result.UserName);
            Assert.AreEqual(MockUsers.MemberEmail, result.UserEmail);
            Assert.AreEqual(MockRoles.MemberName, result.RoleName);
        }

        [TestMethod]
        public async Task GetUserRoleForViewAsyncFailsForAMissingUserRole()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.GetAsync(MockUserRoles.MissingId));
        }

        [TestMethod]
        public async Task GetListAsyncReturnsTheUserRolesWithThePagination()
        {
            var filter = new UserRoleFilterDto { RoleId = MockRoles.MemberId, IsAllData = true };
            _mocks.UserRoleRepository.GetListAsSelectedAsync(filter, Arg.Any<Expression<Func<UserRole, GetUserRoleForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    filter.TotalCount = 2;
                    return MockProjections.ProjectAll<UserRole, GetUserRoleForViewDto>([_data.UserRole(MockUserRoles.AdminMemberId), _data.UserRole(MockUserRoles.MemberMemberId)])(call);
                });

            var result = await _service.GetListAsync(filter);

            CollectionAssert.AreEqual(new List<string> { MockUsers.AdminEmail, MockUsers.MemberEmail }, result.Items.Select(x => x.UserEmail).ToList());
            Assert.AreEqual(2, result.Pagination.TotalCount);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncCreatesAUserRole()
        {
            _mocks.UserRoleRepository.CreateAsync(Arg.Any<UserRole>(), Arg.Any<CancellationToken>()).Returns(call => new UserRole { Id = 30, UserId = call.Arg<UserRole>().UserId, RoleId = call.Arg<UserRole>().RoleId });

            var result = await _service.CreateOrUpdateAsync(new CreateOrUpdateUserRoleDto { UserId = MockUsers.MemberId, RoleId = MockRoles.HeroId });

            Assert.AreEqual(30, result.Id);
            Assert.AreEqual(MockRoles.HeroId, result.RoleId);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsToCreateAnExistingCombination()
        {
            var dto = new CreateOrUpdateUserRoleDto { UserId = MockUsers.AdminId, RoleId = MockRoles.AdminId };
            _mocks.UserRoleRepository.IsExistingToAdd(dto).Returns(true);

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(dto));

            CollectionAssert.AreEqual(new List<string> { Errors.UserRoleTaken }, exception.FieldErrors[nameof(CreateOrUpdateUserRoleDto.RoleId)]);
            await _mocks.UserRoleRepository.DidNotReceiveWithAnyArgs().CreateAsync(null, CancellationToken.None);
            await _mocks.RealtimeNotifier.DidNotReceiveWithAnyArgs().SendAsync<EntityChangeDto<long>>(null, null, null, CancellationToken.None);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncUpdatesAUserRole()
        {
            var dto = new CreateOrUpdateUserRoleDto { Id = MockUserRoles.MemberMemberId, UserId = MockUsers.MemberId, RoleId = MockRoles.HeroId };
            _mocks.UserRoleRepository.UpdateAsync(dto, Arg.Any<CancellationToken>()).Returns(new UserRole { Id = MockUserRoles.MemberMemberId, UserId = MockUsers.MemberId, RoleId = MockRoles.HeroId });

            var result = await _service.CreateOrUpdateAsync(dto);

            Assert.AreEqual(MockRoles.HeroId, result.RoleId);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsToUpdateToAnExistingCombination()
        {
            var dto = new CreateOrUpdateUserRoleDto { Id = MockUserRoles.AdminMemberId, UserId = MockUsers.AdminId, RoleId = MockRoles.AdminId };
            _mocks.UserRoleRepository.IsExistingToUpdate(dto).Returns(true);

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(dto));

            CollectionAssert.AreEqual(new List<string> { Errors.UserRoleTaken }, exception.FieldErrors[nameof(CreateOrUpdateUserRoleDto.RoleId)]);
            await _mocks.UserRoleRepository.DidNotReceiveWithAnyArgs().UpdateAsync(default(CreateOrUpdateUserRoleDto), CancellationToken.None);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsForAMissingUserRole()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.CreateOrUpdateAsync(new CreateOrUpdateUserRoleDto { Id = MockUserRoles.MissingId, UserId = MockUsers.MemberId, RoleId = MockRoles.HeroId }));
        }

        [TestMethod]
        public async Task BulkCreateOrUpdateAsyncCreatesAndUpdatesInOneTransaction()
        {
            var creatingDto = new CreateOrUpdateUserRoleDto { UserId = MockUsers.MemberId, RoleId = MockRoles.HeroId };
            var updatingDto = new CreateOrUpdateUserRoleDto { Id = MockUserRoles.AdminMemberId, UserId = MockUsers.AdminId, RoleId = MockRoles.HeroId };
            _mocks.UserRoleRepository.BulkCreateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>()).Returns([new UserRole { Id = 40 }]);
            _mocks.UserRoleRepository.FilterNotExistingForUpdateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>()).Returns([updatingDto]);
            _mocks.UserRoleRepository.GetNotExistingIdListAsync(Arg.Any<List<long>>(), Arg.Any<CancellationToken>()).Returns(new List<long>());
            _mocks.UserRoleRepository.BulkUpdateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>()).Returns([new UserRole { Id = MockUserRoles.AdminMemberId }]);

            var result = await _service.BulkCreateOrUpdateAsync([creatingDto, updatingDto]);

            CollectionAssert.AreEqual(new List<long> { 40, MockUserRoles.AdminMemberId }, result.Select(x => x.Id).ToList());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task BulkCreateOrUpdateAsyncFailsForAMissingIdWithoutCommitting()
        {
            var updatingDto = new CreateOrUpdateUserRoleDto { Id = MockUserRoles.MissingId, UserId = MockUsers.AdminId, RoleId = MockRoles.HeroId };
            _mocks.UserRoleRepository.FilterNotExistingForUpdateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>()).Returns([updatingDto]);
            _mocks.UserRoleRepository.GetNotExistingIdListAsync(Arg.Any<List<long>>(), Arg.Any<CancellationToken>()).Returns([MockUserRoles.MissingId]);

            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.BulkCreateOrUpdateAsync([updatingDto]));
            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
        }

        [TestMethod]
        public async Task AssignRoleToUsersAsyncRemovesTheUnlistedUsersAndAddsTheNewOnesInOneTransaction()
        {
            _mocks.UserRoleRepository.FilterNotExistingForCreateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<List<CreateOrUpdateUserRoleDto>>().Where(x => x.UserId != MockUsers.AdminId).ToList());

            await _service.AssignRoleToUsersAsync(new AssignRoleToUsersDto { RoleId = MockRoles.MemberId, UserIdList = [MockUsers.AdminId, MockUsers.LockedId] });

            await _mocks.UserRoleRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<UserRole, bool>>>(x =>
                MockProjections.Matches(x, new UserRole { RoleId = MockRoles.MemberId, UserId = MockUsers.MemberId })
                && !MockProjections.Matches(x, new UserRole { RoleId = MockRoles.MemberId, UserId = MockUsers.AdminId })
                && !MockProjections.Matches(x, new UserRole { RoleId = MockRoles.MemberId, UserId = MockUsers.LockedId })
                && !MockProjections.Matches(x, new UserRole { RoleId = MockRoles.AdminId, UserId = MockUsers.MemberId })), Arg.Any<CancellationToken>());
            await _mocks.UserRoleRepository.Received(1).BulkCreateAsync(Arg.Is<List<CreateOrUpdateUserRoleDto>>(x => x.Count == 1 && x[0].UserId == MockUsers.LockedId && x[0].RoleId == MockRoles.MemberId), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task AssignRoleToUsersAsyncIgnoresDuplicatedUserIds()
        {
            await _service.AssignRoleToUsersAsync(new AssignRoleToUsersDto { RoleId = MockRoles.MemberId, UserIdList = [MockUsers.LockedId, MockUsers.LockedId] });

            await _mocks.UserRepository.Received(1).GetNotExistingIdListAsync(Arg.Is<List<int>>(x => x.SequenceEqual(new[] { MockUsers.LockedId })), Arg.Any<CancellationToken>());
            await _mocks.UserRoleRepository.Received(1).FilterNotExistingForCreateAsync(Arg.Is<List<CreateOrUpdateUserRoleDto>>(x => x.Count == 1), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task AssignRoleToUsersAsyncWithAnEmptyListRemovesEveryUserOfTheRole()
        {
            await _service.AssignRoleToUsersAsync(new AssignRoleToUsersDto { RoleId = MockRoles.MemberId, UserIdList = [] });

            await _mocks.UserRoleRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<UserRole, bool>>>(x =>
                MockProjections.Matches(x, new UserRole { RoleId = MockRoles.MemberId, UserId = MockUsers.AdminId })
                && MockProjections.Matches(x, new UserRole { RoleId = MockRoles.MemberId, UserId = MockUsers.MemberId })), Arg.Any<CancellationToken>());
            await _mocks.UserRoleRepository.Received(1).BulkCreateAsync(Arg.Is<List<CreateOrUpdateUserRoleDto>>(x => x.Count == 0), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task AssignRoleToUsersAsyncFailsForAMissingRoleWithoutAnyChange()
        {
            _mocks.RoleRepository.GetNotExistingIdListAsync(Arg.Any<List<short>>(), Arg.Any<CancellationToken>()).Returns([MockRoles.MissingId]);

            var exception = await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.AssignRoleToUsersAsync(new AssignRoleToUsersDto { RoleId = MockRoles.MissingId, UserIdList = [MockUsers.AdminId] }));

            Assert.AreEqual(nameof(Role), exception.Message);
            await AssertNoAssignmentChangeAsync();
        }

        [TestMethod]
        public async Task AssignRoleToUsersAsyncFailsForAMissingUserWithoutAnyChange()
        {
            _mocks.UserRepository.GetNotExistingIdListAsync(Arg.Any<List<int>>(), Arg.Any<CancellationToken>()).Returns([MockUsers.MissingId]);

            var exception = await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.AssignRoleToUsersAsync(new AssignRoleToUsersDto { RoleId = MockRoles.MemberId, UserIdList = [MockUsers.AdminId, MockUsers.MissingId] }));

            StringAssert.Contains(exception.Message, "[999]");
            await AssertNoAssignmentChangeAsync();
        }

        [TestMethod]
        public async Task AssignRoleToUsersAsyncDoesNotCommitWhenSavingFails()
        {
            _mocks.UserRoleRepository.BulkCreateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.AssignRoleToUsersAsync(new AssignRoleToUsersDto { RoleId = MockRoles.MemberId, UserIdList = [MockUsers.LockedId] }));
            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await _mocks.Transaction.Received(1).DisposeAsync();
        }

        [TestMethod]
        public async Task AssignRolesToUserAsyncRemovesTheUnlistedRolesAndAddsTheNewOnesInOneTransaction()
        {
            _mocks.UserRoleRepository.FilterNotExistingForCreateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<List<CreateOrUpdateUserRoleDto>>().Where(x => x.RoleId != MockRoles.MemberId).ToList());

            await _service.AssignRolesToUserAsync(new AssignRolesToUserDto { UserId = MockUsers.MemberId, RoleIdList = [MockRoles.MemberId, MockRoles.HeroId, MockRoles.HeroId] });

            await _mocks.RoleRepository.Received(1).GetNotExistingIdListAsync(Arg.Is<List<short>>(x => x.SequenceEqual(new short[] { MockRoles.MemberId, MockRoles.HeroId })), Arg.Any<CancellationToken>());
            await _mocks.UserRoleRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<UserRole, bool>>>(x =>
                MockProjections.Matches(x, new UserRole { UserId = MockUsers.MemberId, RoleId = MockRoles.DeletedId })
                && !MockProjections.Matches(x, new UserRole { UserId = MockUsers.MemberId, RoleId = MockRoles.MemberId })
                && !MockProjections.Matches(x, new UserRole { UserId = MockUsers.MemberId, RoleId = MockRoles.HeroId })
                && !MockProjections.Matches(x, new UserRole { UserId = MockUsers.AdminId, RoleId = MockRoles.DeletedId })), Arg.Any<CancellationToken>());
            await _mocks.UserRoleRepository.Received(1).BulkCreateAsync(Arg.Is<List<CreateOrUpdateUserRoleDto>>(x => x.Count == 1 && x[0].UserId == MockUsers.MemberId && x[0].RoleId == MockRoles.HeroId), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task AssignRolesToUserAsyncWithAnEmptyListRemovesEveryRoleOfTheUser()
        {
            await _service.AssignRolesToUserAsync(new AssignRolesToUserDto { UserId = MockUsers.AdminId, RoleIdList = [] });

            await _mocks.UserRoleRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<UserRole, bool>>>(x =>
                MockProjections.Matches(x, new UserRole { UserId = MockUsers.AdminId, RoleId = MockRoles.AdminId })
                && MockProjections.Matches(x, new UserRole { UserId = MockUsers.AdminId, RoleId = MockRoles.MemberId })
                && !MockProjections.Matches(x, new UserRole { UserId = MockUsers.MemberId, RoleId = MockRoles.MemberId })), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task AssignRolesToUserAsyncFailsForAMissingUserWithoutAnyChange()
        {
            _mocks.UserRepository.GetNotExistingIdListAsync(Arg.Any<List<int>>(), Arg.Any<CancellationToken>()).Returns([MockUsers.MissingId]);

            var exception = await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.AssignRolesToUserAsync(new AssignRolesToUserDto { UserId = MockUsers.MissingId, RoleIdList = [MockRoles.MemberId] }));

            Assert.AreEqual(nameof(User), exception.Message);
            await AssertNoAssignmentChangeAsync();
        }

        [TestMethod]
        public async Task AssignRolesToUserAsyncFailsForAMissingRoleWithoutAnyChange()
        {
            _mocks.RoleRepository.GetNotExistingIdListAsync(Arg.Any<List<short>>(), Arg.Any<CancellationToken>()).Returns([MockRoles.MissingId]);

            var exception = await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.AssignRolesToUserAsync(new AssignRolesToUserDto { UserId = MockUsers.MemberId, RoleIdList = [MockRoles.MemberId, MockRoles.MissingId] }));

            StringAssert.Contains(exception.Message, "[999]");
            await AssertNoAssignmentChangeAsync();
        }

        [TestMethod]
        public async Task AssignRolesToUserAsyncDoesNotCommitWhenSavingFails()
        {
            _mocks.UserRoleRepository.BulkDeleteAsync(Arg.Any<Expression<Func<UserRole, bool>>>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.AssignRolesToUserAsync(new AssignRolesToUserDto { UserId = MockUsers.MemberId, RoleIdList = [MockRoles.HeroId] }));
            await _mocks.UserRoleRepository.DidNotReceiveWithAnyArgs().BulkCreateAsync(default(List<CreateOrUpdateUserRoleDto>), CancellationToken.None);
            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await _mocks.Transaction.Received(1).DisposeAsync();
        }

        [TestMethod]
        public async Task DeleteAsyncDeletesTheUserRole()
        {
            _mocks.UserRoleRepository.DeleteAsync(MockUserRoles.AdminMemberId, Arg.Any<CancellationToken>()).Returns(true);

            await _service.DeleteAsync(MockUserRoles.AdminMemberId);
        }

        [TestMethod]
        public async Task DeleteAsyncFailsForAMissingUserRole()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.DeleteAsync(MockUserRoles.MissingId));
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncNotifiesTheUserRoleGroup()
        {
            var creatingDto = new CreateOrUpdateUserRoleDto { UserId = MockUsers.MemberId, RoleId = MockRoles.HeroId };
            var updatingDto = new CreateOrUpdateUserRoleDto { Id = MockUserRoles.MemberMemberId, UserId = MockUsers.MemberId, RoleId = MockRoles.AdminId };
            _mocks.UserRoleRepository.CreateAsync(Arg.Any<UserRole>(), Arg.Any<CancellationToken>()).Returns(new UserRole { Id = 30, UserId = MockUsers.MemberId, RoleId = MockRoles.HeroId });
            _mocks.UserRoleRepository.UpdateAsync(updatingDto, Arg.Any<CancellationToken>()).Returns(new UserRole { Id = MockUserRoles.MemberMemberId, UserId = MockUsers.MemberId, RoleId = MockRoles.AdminId });

            await _service.CreateOrUpdateAsync(creatingDto);
            await _service.CreateOrUpdateAsync(updatingDto);

            await AssertUserRoleChangeSentAsync(30, EntityChangeAction.Created);
            await AssertUserRoleChangeSentAsync(MockUserRoles.MemberMemberId, EntityChangeAction.Updated);
        }

        [TestMethod]
        public async Task BulkCreateOrUpdateAsyncNotifiesEverySavedUserRole()
        {
            var creatingDto = new CreateOrUpdateUserRoleDto { UserId = MockUsers.MemberId, RoleId = MockRoles.HeroId };
            var updatingDto = new CreateOrUpdateUserRoleDto { Id = MockUserRoles.AdminMemberId, UserId = MockUsers.AdminId, RoleId = MockRoles.HeroId };
            _mocks.UserRoleRepository.BulkCreateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>()).Returns([new UserRole { Id = 40 }]);
            _mocks.UserRoleRepository.FilterNotExistingForUpdateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>()).Returns([updatingDto]);
            _mocks.UserRoleRepository.GetNotExistingIdListAsync(Arg.Any<List<long>>(), Arg.Any<CancellationToken>()).Returns(new List<long>());
            _mocks.UserRoleRepository.BulkUpdateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>()).Returns([new UserRole { Id = MockUserRoles.AdminMemberId }]);

            await _service.BulkCreateOrUpdateAsync([creatingDto, updatingDto]);

            await AssertUserRoleChangeSentAsync(40, EntityChangeAction.Created);
            await AssertUserRoleChangeSentAsync(MockUserRoles.AdminMemberId, EntityChangeAction.Updated);
        }

        [TestMethod]
        public async Task AssignRoleToUsersAsyncNotifiesTheRemovedAndAddedUserRoles()
        {
            _mocks.UserRoleRepository.BulkDeleteAsync(Arg.Any<Expression<Func<UserRole, bool>>>(), Arg.Any<CancellationToken>()).Returns([MockUserRoles.AdminMemberId]);
            _mocks.UserRoleRepository.BulkCreateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>()).Returns([new UserRole { Id = 50 }]);

            await _service.AssignRoleToUsersAsync(new AssignRoleToUsersDto { RoleId = MockRoles.MemberId, UserIdList = [MockUsers.LockedId] });

            await AssertUserRoleChangeSentAsync(MockUserRoles.AdminMemberId, EntityChangeAction.Deleted);
            await AssertUserRoleChangeSentAsync(50, EntityChangeAction.Created);
            await _mocks.RealtimeNotifier.Received(2).SendAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<EntityChangeDto<long>>(), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task AssignRolesToUserAsyncNotifiesTheRemovedAndAddedUserRoles()
        {
            _mocks.UserRoleRepository.BulkDeleteAsync(Arg.Any<Expression<Func<UserRole, bool>>>(), Arg.Any<CancellationToken>()).Returns([MockUserRoles.MemberMemberId]);
            _mocks.UserRoleRepository.BulkCreateAsync(Arg.Any<List<CreateOrUpdateUserRoleDto>>(), Arg.Any<CancellationToken>()).Returns([new UserRole { Id = 60 }]);

            await _service.AssignRolesToUserAsync(new AssignRolesToUserDto { UserId = MockUsers.MemberId, RoleIdList = [MockRoles.HeroId] });

            await AssertUserRoleChangeSentAsync(MockUserRoles.MemberMemberId, EntityChangeAction.Deleted);
            await AssertUserRoleChangeSentAsync(60, EntityChangeAction.Created);
            await _mocks.RealtimeNotifier.Received(2).SendAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<EntityChangeDto<long>>(), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task AssignmentsWithoutChangesSendNothing()
        {
            await _service.AssignRoleToUsersAsync(new AssignRoleToUsersDto { RoleId = MockRoles.MemberId, UserIdList = [MockUsers.AdminId, MockUsers.MemberId] });
            await _service.AssignRolesToUserAsync(new AssignRolesToUserDto { UserId = MockUsers.AdminId, RoleIdList = [MockRoles.AdminId, MockRoles.MemberId] });

            await _mocks.RealtimeNotifier.DidNotReceiveWithAnyArgs().SendAsync<EntityChangeDto<long>>(null, null, null, CancellationToken.None);
        }

        [TestMethod]
        public async Task DeleteAsyncNotifiesTheUserRoleGroup()
        {
            _mocks.UserRoleRepository.DeleteAsync(MockUserRoles.AdminMemberId, Arg.Any<CancellationToken>()).Returns(true);

            await _service.DeleteAsync(MockUserRoles.AdminMemberId);

            await AssertUserRoleChangeSentAsync(MockUserRoles.AdminMemberId, EntityChangeAction.Deleted);
        }

        private async Task AssertUserRoleChangeSentAsync(long userRoleId, EntityChangeAction action)
        {
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(UserRole)), Realtime.Method.EntityChange(nameof(UserRole)),
                Arg.Is<EntityChangeDto<long>>(x => x.EntityId == userRoleId && x.Action == action), Arg.Any<CancellationToken>());
        }

        private async Task AssertNoAssignmentChangeAsync()
        {
            await _mocks.UserRoleRepository.DidNotReceiveWithAnyArgs().BeginTransactionAsync(CancellationToken.None);
            await _mocks.UserRoleRepository.DidNotReceiveWithAnyArgs().BulkDeleteAsync(null);
            await _mocks.UserRoleRepository.DidNotReceiveWithAnyArgs().BulkCreateAsync(default(List<CreateOrUpdateUserRoleDto>), CancellationToken.None);
        }
    }
}
