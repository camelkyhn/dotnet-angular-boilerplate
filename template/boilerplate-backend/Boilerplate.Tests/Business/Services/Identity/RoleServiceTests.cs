using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Roles;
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
    public sealed class RoleServiceTests
    {
        private ServiceMocks _mocks;
        private MockDataSet _data;
        private RoleService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _data = new MockDataSet().LinkNavigations();
            _service = _mocks.CreateRoleService();
        }

        [TestMethod]
        public async Task GetRoleForViewAsyncReturnsTheRoleWithItsAuditors()
        {
            _mocks.RoleRepository.GetAsSelectedAsync(MockRoles.MemberId, Arg.Any<Expression<Func<Role, GetRoleForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(MockProjections.Project<Role, GetRoleForViewDto>(_data.Role(MockRoles.MemberId)));

            var result = await _service.GetAsync(MockRoles.MemberId);

            Assert.AreEqual(MockRoles.MemberName, result.Role.Name);
            Assert.AreEqual("Admin User", result.Creator.FullName);
            Assert.AreEqual(MockClock.DaysAgo(25), result.Creator.AuditedTime);
            Assert.AreEqual(MockUsers.MemberId, result.LastModifier.Id);
            Assert.AreEqual("Mira Member", result.LastModifier.FullName);
            Assert.AreEqual(MockClock.DaysAgo(2), result.LastModifier.AuditedTime);
            Assert.IsTrue(result.IsCreatedByCurrentUser);
        }

        [TestMethod]
        public async Task GetRoleForViewAsyncUsesTheCreatorAsTheLastModifierOfAnUnmodifiedRole()
        {
            _mocks.Session.UserId = MockUsers.MemberId;
            _mocks.RoleRepository.GetAsSelectedAsync(MockRoles.AdminId, Arg.Any<Expression<Func<Role, GetRoleForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(MockProjections.Project<Role, GetRoleForViewDto>(_data.Role(MockRoles.AdminId)));

            var result = await _service.GetAsync(MockRoles.AdminId);

            Assert.AreEqual(MockUsers.AdminId, result.LastModifier.Id);
            Assert.AreEqual("Admin User", result.LastModifier.FullName);
            Assert.AreEqual(MockClock.DaysAgo(30), result.LastModifier.AuditedTime);
            Assert.IsFalse(result.IsCreatedByCurrentUser);
        }

        [TestMethod]
        public async Task GetRoleForViewAsyncFailsForAMissingRole()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.GetAsync(MockRoles.MissingId));
        }

        [TestMethod]
        public async Task GetRoleForViewAsyncFailsWhenTheRepositoryThrows()
        {
            _mocks.RoleRepository.GetAsSelectedAsync(MockRoles.AdminId, Arg.Any<Expression<Func<Role, GetRoleForViewDto>>>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new InvalidOperationException("Database is down."));

            var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.GetAsync(MockRoles.AdminId));

            Assert.AreEqual("Database is down.", exception.Message);
        }

        [TestMethod]
        public async Task GetListAsyncReturnsTheRolesWithThePagination()
        {
            var filter = new RoleFilterDto { PageSize = 2, PageNumber = 3 };
            _mocks.RoleRepository.GetListAsSelectedAsync(filter, Arg.Any<Expression<Func<Role, GetRoleForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    filter.TotalCount = 7;
                    return MockProjections.ProjectAll<Role, GetRoleForViewDto>([_data.Role(MockRoles.AdminId), _data.Role(MockRoles.HeroId)])(call);
                });

            var result = await _service.GetListAsync(filter);

            Assert.HasCount(2, result.Items);
            Assert.AreEqual(MockRoles.HeroName, result.Items[1].Role.Name);
            Assert.AreEqual(7, result.Pagination.TotalCount);
            Assert.AreEqual(2, result.Pagination.PageSize);
            Assert.AreEqual(3, result.Pagination.PageNumber);
        }

        [TestMethod]
        public async Task GetListAsyncFailsWhenTheRepositoryThrows()
        {
            _mocks.RoleRepository.GetListAsSelectedAsync(Arg.Any<RoleFilterDto>(), Arg.Any<Expression<Func<Role, GetRoleForViewDto>>>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new InvalidOperationException());

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.GetListAsync(new RoleFilterDto()));
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncCreatesARoleAndNotifiesTheGroup()
        {
            _mocks.RoleRepository.CreateAsync(Arg.Any<Role>(), Arg.Any<CancellationToken>()).Returns(call => new Role { Id = 7, Name = call.Arg<Role>().Name });

            var result = await _service.CreateOrUpdateAsync(new CreateOrUpdateRoleDto { Name = "Bard" });

            Assert.AreEqual(7, result.Id);
            Assert.AreEqual("Bard", result.Name);
            await _mocks.RoleRepository.Received(1).CreateAsync(Arg.Is<Role>(x => x.Name == "Bard"), Arg.Any<CancellationToken>());
            await AssertRoleChangeSentAsync(7, EntityChangeAction.Created);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncUpdatesARoleAndNotifiesTheGroup()
        {
            var dto = new CreateOrUpdateRoleDto { Id = MockRoles.HeroId, Name = "Champion" };
            _mocks.RoleRepository.UpdateAsync(dto, Arg.Any<CancellationToken>()).Returns(new Role { Id = MockRoles.HeroId, Name = "Champion" });

            var result = await _service.CreateOrUpdateAsync(dto);

            Assert.AreEqual("Champion", result.Name);
            await _mocks.RoleRepository.DidNotReceiveWithAnyArgs().CreateAsync(null, CancellationToken.None);
            await AssertRoleChangeSentAsync(MockRoles.HeroId, EntityChangeAction.Updated);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsForAnExistingName()
        {
            _mocks.RoleRepository.IsNameTakenAsync(MockRoles.MemberName, MockRoles.HeroId, Arg.Any<CancellationToken>()).Returns(true);

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(new CreateOrUpdateRoleDto { Id = MockRoles.HeroId, Name = MockRoles.MemberName }));

            CollectionAssert.AreEqual(new List<string> { Errors.RoleNameTaken }, exception.FieldErrors[nameof(CreateOrUpdateRoleDto.Name)]);
            await _mocks.RoleRepository.DidNotReceiveWithAnyArgs().UpdateAsync(default(CreateOrUpdateRoleDto), CancellationToken.None);
            await AssertNoRoleChangeSentAsync();
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsForAMissingRole()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.CreateOrUpdateAsync(new CreateOrUpdateRoleDto { Id = MockRoles.MissingId, Name = "Ghost" }));
            await AssertNoRoleChangeSentAsync();
        }

        [TestMethod]
        public async Task DeleteAsyncDeletesTheRoleWithItsAssignmentsAndNotifiesTheGroup()
        {
            _mocks.RoleRepository.DeleteAsync(MockRoles.HeroId, Arg.Any<CancellationToken>()).Returns(true);
            _mocks.UserRoleRepository.BulkDeleteAsync(Arg.Any<Expression<Func<UserRole, bool>>>(), Arg.Any<CancellationToken>()).Returns([21L, 22L]);
            _mocks.RolePermissionRepository.BulkDeleteAsync(Arg.Any<Expression<Func<RolePermission, bool>>>(), Arg.Any<CancellationToken>()).Returns([31]);

            await _service.DeleteAsync(MockRoles.HeroId);

            await _mocks.RolePermissionRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<RolePermission, bool>>>(x =>
                MockProjections.Matches(x, new RolePermission { RoleId = MockRoles.HeroId }) && !MockProjections.Matches(x, new RolePermission { RoleId = MockRoles.AdminId })), Arg.Any<CancellationToken>());
            await _mocks.UserRoleRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<UserRole, bool>>>(x =>
                MockProjections.Matches(x, new UserRole { RoleId = MockRoles.HeroId }) && !MockProjections.Matches(x, new UserRole { RoleId = MockRoles.AdminId })), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await AssertRoleChangeSentAsync(MockRoles.HeroId, EntityChangeAction.Deleted);
            await _mocks.RealtimeNotifier.Received(2).SendAsync(Realtime.Group.Entity(nameof(UserRole)), Realtime.Method.EntityChange(nameof(UserRole)),
                Arg.Is<EntityChangeDto<long>>(x => (x.EntityId == 21 || x.EntityId == 22) && x.Action == EntityChangeAction.Deleted), Arg.Any<CancellationToken>());
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(RolePermission)), Realtime.Method.EntityChange(nameof(RolePermission)),
                Arg.Is<EntityChangeDto<int>>(x => x.EntityId == 31 && x.Action == EntityChangeAction.Deleted), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task DeleteAsyncFailsForAMissingRoleWithoutCommitting()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.DeleteAsync(MockRoles.MissingId));
            await _mocks.UserRoleRepository.DidNotReceiveWithAnyArgs().BulkDeleteAsync(null);
            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await _mocks.Transaction.Received(1).DisposeAsync();
            await AssertNoRoleChangeSentAsync();
        }

        private async Task AssertRoleChangeSentAsync(short roleId, EntityChangeAction action)
        {
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(Role)), Realtime.Method.EntityChange(nameof(Role)),
                Arg.Is<EntityChangeDto<short>>(x => x.EntityId == roleId && x.Action == action), Arg.Any<CancellationToken>());
        }

        private async Task AssertNoRoleChangeSentAsync()
        {
            await _mocks.RealtimeNotifier.DidNotReceiveWithAnyArgs().SendAsync<EntityChangeDto<short>>(null, null, null, CancellationToken.None);
        }
    }
}
