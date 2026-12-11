using System;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Permissions;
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
    public sealed class PermissionServiceTests
    {
        private ServiceMocks _mocks;
        private MockDataSet _data;
        private PermissionService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _data = new MockDataSet().LinkNavigations();
            _service = _mocks.CreatePermissionService();
        }

        [TestMethod]
        public async Task GetPermissionForViewAsyncReturnsThePermissionWithItsAuditors()
        {
            _mocks.PermissionRepository.GetAsSelectedAsync(MockPermissions.RoleGetId, Arg.Any<Expression<Func<Permission, GetPermissionForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(MockProjections.Project<Permission, GetPermissionForViewDto>(_data.Permission(MockPermissions.RoleGetId)));

            var result = await _service.GetAsync(MockPermissions.RoleGetId);

            Assert.AreEqual(Permissions.IdentityRoleGet, result.Permission.Name);
            Assert.AreEqual("Admin User", result.Creator.FullName);
            Assert.AreEqual("Admin User", result.LastModifier.FullName);
            Assert.IsTrue(result.IsCreatedByCurrentUser);
        }

        [TestMethod]
        public async Task GetPermissionForViewAsyncFailsForAMissingPermission()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.GetAsync(MockPermissions.MissingId));
        }

        [TestMethod]
        public async Task GetListAsyncReturnsThePermissionsWithThePagination()
        {
            var filter = new PermissionFilterDto { PageSize = 10, PageNumber = 1 };
            _mocks.PermissionRepository.GetListAsSelectedAsync(filter, Arg.Any<Expression<Func<Permission, GetPermissionForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    filter.TotalCount = 3;
                    return MockProjections.ProjectAll<Permission, GetPermissionForViewDto>([_data.Permission(MockPermissions.RoleGetListId)])(call);
                });

            var result = await _service.GetListAsync(filter);

            Assert.AreEqual(Permissions.IdentityRoleGetList, result.Items[0].Permission.Name);
            Assert.AreEqual(3, result.Pagination.TotalCount);
        }

        [TestMethod]
        public async Task GetListAsyncFailsWhenTheRepositoryThrows()
        {
            _mocks.PermissionRepository.GetListAsSelectedAsync(Arg.Any<PermissionFilterDto>(), Arg.Any<Expression<Func<Permission, GetPermissionForViewDto>>>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new InvalidOperationException());

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.GetListAsync(new PermissionFilterDto()));
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncCreatesAPermission()
        {
            _mocks.PermissionRepository.CreateAsync(Arg.Any<Permission>(), Arg.Any<CancellationToken>()).Returns(call => new Permission { Id = 9, Name = call.Arg<Permission>().Name });

            var result = await _service.CreateOrUpdateAsync(new CreateOrUpdatePermissionDto { Name = "Identity.Game.Get" });

            Assert.AreEqual(9, result.Id);
            Assert.AreEqual("Identity.Game.Get", result.Name);
            await AssertPermissionChangeSentAsync(9, EntityChangeAction.Created);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncUpdatesAPermission()
        {
            var dto = new CreateOrUpdatePermissionDto { Id = MockPermissions.RoleGetId, Name = "Identity.Role.Read" };
            _mocks.PermissionRepository.UpdateAsync(dto, Arg.Any<CancellationToken>()).Returns(new Permission { Id = MockPermissions.RoleGetId, Name = "Identity.Role.Read" });

            var result = await _service.CreateOrUpdateAsync(dto);

            Assert.AreEqual("Identity.Role.Read", result.Name);
            await _mocks.PermissionRepository.DidNotReceiveWithAnyArgs().CreateAsync(null, CancellationToken.None);
            await AssertPermissionChangeSentAsync(MockPermissions.RoleGetId, EntityChangeAction.Updated);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsForAMissingPermission()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.CreateOrUpdateAsync(new CreateOrUpdatePermissionDto { Id = MockPermissions.MissingId, Name = "Identity.Ghost" }));
            await AssertNoPermissionChangeSentAsync();
        }

        [TestMethod]
        public async Task DeleteAsyncDeletesThePermissionWithItsRoleAssignments()
        {
            _mocks.PermissionRepository.DeleteAsync(MockPermissions.RoleDeleteId, Arg.Any<CancellationToken>()).Returns(true);
            _mocks.RolePermissionRepository.BulkDeleteAsync(Arg.Any<Expression<Func<RolePermission, bool>>>(), Arg.Any<CancellationToken>()).Returns([MockRolePermissions.AdminRoleDeleteId]);

            await _service.DeleteAsync(MockPermissions.RoleDeleteId);

            await _mocks.RolePermissionRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<RolePermission, bool>>>(x =>
                MockProjections.Matches(x, new RolePermission { PermissionId = MockPermissions.RoleDeleteId }) && !MockProjections.Matches(x, new RolePermission { PermissionId = MockPermissions.RoleGetId })), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await AssertPermissionChangeSentAsync(MockPermissions.RoleDeleteId, EntityChangeAction.Deleted);
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(RolePermission)), Realtime.Method.EntityChange(nameof(RolePermission)),
                Arg.Is<EntityChangeDto<int>>(x => x.EntityId == MockRolePermissions.AdminRoleDeleteId && x.Action == EntityChangeAction.Deleted), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task DeleteAsyncFailsForAMissingPermissionWithoutCommitting()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.DeleteAsync(MockPermissions.MissingId));
            await _mocks.RolePermissionRepository.DidNotReceiveWithAnyArgs().BulkDeleteAsync(null);
            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await AssertNoPermissionChangeSentAsync();
        }

        private async Task AssertPermissionChangeSentAsync(short permissionId, EntityChangeAction action)
        {
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(Permission)), Realtime.Method.EntityChange(nameof(Permission)),
                Arg.Is<EntityChangeDto<short>>(x => x.EntityId == permissionId && x.Action == action), Arg.Any<CancellationToken>());
        }

        private async Task AssertNoPermissionChangeSentAsync()
        {
            await _mocks.RealtimeNotifier.DidNotReceiveWithAnyArgs().SendAsync<EntityChangeDto<short>>(null, null, null, CancellationToken.None);
        }
    }
}
