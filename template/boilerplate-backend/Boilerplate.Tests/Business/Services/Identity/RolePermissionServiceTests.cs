using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.RolePermissions;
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
    public sealed class RolePermissionServiceTests
    {
        private ServiceMocks _mocks;
        private MockDataSet _data;
        private RolePermissionService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _data = new MockDataSet().LinkNavigations();
            _service = _mocks.CreateRolePermissionService();
            _mocks.PermissionRepository.GetNotExistingIdListAsync(Arg.Any<List<short>>(), Arg.Any<CancellationToken>()).Returns(new List<short>());
            _mocks.RoleRepository.GetNotExistingIdListAsync(Arg.Any<List<short>>(), Arg.Any<CancellationToken>()).Returns(new List<short>());
            _mocks.RolePermissionRepository.FilterNotExistingForCreateAsync(Arg.Any<List<CreateOrUpdateRolePermissionDto>>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<List<CreateOrUpdateRolePermissionDto>>());
        }

        [TestMethod]
        public async Task GetRolePermissionForViewAsyncReturnsTheRoleAndPermissionNames()
        {
            _mocks.RolePermissionRepository.GetAsSelectedAsync(MockRolePermissions.MemberRoleGetListId, Arg.Any<Expression<Func<RolePermission, GetRolePermissionForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(MockProjections.Project<RolePermission, GetRolePermissionForViewDto>(_data.RolePermission(MockRolePermissions.MemberRoleGetListId)));

            var result = await _service.GetAsync(MockRolePermissions.MemberRoleGetListId);

            Assert.AreEqual(MockRoles.MemberId, result.RolePermission.RoleId);
            Assert.AreEqual(MockRoles.MemberName, result.RoleName);
            Assert.AreEqual(Permissions.IdentityRoleGetList, result.PermissionName);
            Assert.AreEqual("Admin User", result.Creator.FullName);
        }

        [TestMethod]
        public async Task GetRolePermissionForViewAsyncFailsForAMissingRolePermission()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.GetAsync(MockRolePermissions.MissingId));
        }

        [TestMethod]
        public async Task GetListAsyncReturnsTheRolePermissionsWithThePagination()
        {
            var filter = new RolePermissionFilterDto { RoleId = MockRoles.AdminId };
            _mocks.RolePermissionRepository.GetListAsSelectedAsync(filter, Arg.Any<Expression<Func<RolePermission, GetRolePermissionForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    filter.TotalCount = 2;
                    return MockProjections.ProjectAll<RolePermission, GetRolePermissionForViewDto>([_data.RolePermission(MockRolePermissions.AdminRoleGetId), _data.RolePermission(MockRolePermissions.AdminRoleDeleteId)])(call);
                });

            var result = await _service.GetListAsync(filter);

            CollectionAssert.AreEqual(new List<string> { Permissions.IdentityRoleGet, Permissions.IdentityRoleDelete }, result.Items.Select(x => x.PermissionName).ToList());
            Assert.AreEqual(2, result.Pagination.TotalCount);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncCreatesARolePermission()
        {
            var dto = new CreateOrUpdateRolePermissionDto { RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetId };
            _mocks.RolePermissionRepository.CreateAsync(Arg.Any<RolePermission>(), Arg.Any<CancellationToken>()).Returns(call => new RolePermission { Id = 10, RoleId = call.Arg<RolePermission>().RoleId, PermissionId = call.Arg<RolePermission>().PermissionId });

            var result = await _service.CreateOrUpdateAsync(dto);

            Assert.AreEqual(10, result.Id);
            Assert.AreEqual(MockPermissions.RoleGetId, result.PermissionId);
            await AssertRolePermissionChangeSentAsync(10, EntityChangeAction.Created);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsToCreateAnExistingCombination()
        {
            var dto = new CreateOrUpdateRolePermissionDto { RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetId };
            _mocks.RolePermissionRepository.IsExistingToAdd(dto).Returns(true);

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(dto));

            CollectionAssert.AreEqual(new List<string> { Errors.RolePermissionTaken }, exception.FieldErrors[nameof(CreateOrUpdateRolePermissionDto.PermissionId)]);
            await _mocks.RolePermissionRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(RolePermission), CancellationToken.None);
            await AssertNoRolePermissionChangeSentAsync();
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncUpdatesARolePermission()
        {
            var dto = new CreateOrUpdateRolePermissionDto { Id = MockRolePermissions.MemberRoleGetListId, RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetId };
            _mocks.RolePermissionRepository.UpdateAsync(dto, Arg.Any<CancellationToken>()).Returns(new RolePermission { Id = MockRolePermissions.MemberRoleGetListId, RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetId });

            var result = await _service.CreateOrUpdateAsync(dto);

            Assert.AreEqual(MockPermissions.RoleGetId, result.PermissionId);
            await AssertRolePermissionChangeSentAsync(MockRolePermissions.MemberRoleGetListId, EntityChangeAction.Updated);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsToUpdateToAnExistingCombination()
        {
            var dto = new CreateOrUpdateRolePermissionDto { Id = MockRolePermissions.AdminRoleGetListId, RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetId };
            _mocks.RolePermissionRepository.IsExistingToUpdate(dto).Returns(true);

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(dto));

            CollectionAssert.AreEqual(new List<string> { Errors.RolePermissionTaken }, exception.FieldErrors[nameof(CreateOrUpdateRolePermissionDto.PermissionId)]);
            await _mocks.RolePermissionRepository.DidNotReceiveWithAnyArgs().UpdateAsync(default(CreateOrUpdateRolePermissionDto), CancellationToken.None);
            await AssertNoRolePermissionChangeSentAsync();
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsForAMissingRolePermission()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.CreateOrUpdateAsync(new CreateOrUpdateRolePermissionDto { Id = MockRolePermissions.MissingId, RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetId }));
        }

        [TestMethod]
        public async Task BulkCreateOrUpdateAsyncCreatesTheNewAndUpdatesTheExistingOnesInOneTransaction()
        {
            var creatingDto = new CreateOrUpdateRolePermissionDto { RoleId = MockRoles.HeroId, PermissionId = MockPermissions.RoleGetId };
            var duplicatedDto = new CreateOrUpdateRolePermissionDto { RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetId };
            var updatingDto = new CreateOrUpdateRolePermissionDto { Id = MockRolePermissions.MemberRoleGetListId, RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetId };
            _mocks.RolePermissionRepository.FilterNotExistingForCreateAsync(Arg.Any<List<CreateOrUpdateRolePermissionDto>>(), Arg.Any<CancellationToken>()).Returns([creatingDto]);
            _mocks.RolePermissionRepository.BulkCreateAsync(Arg.Any<List<CreateOrUpdateRolePermissionDto>>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<List<CreateOrUpdateRolePermissionDto>>().Select(x => new RolePermission { Id = 20, RoleId = x.RoleId, PermissionId = x.PermissionId }).ToList());
            _mocks.RolePermissionRepository.FilterNotExistingForUpdateAsync(Arg.Any<List<CreateOrUpdateRolePermissionDto>>(), Arg.Any<CancellationToken>()).Returns([updatingDto]);
            _mocks.RolePermissionRepository.GetNotExistingIdListAsync(Arg.Any<List<int>>(), Arg.Any<CancellationToken>()).Returns(new List<int>());
            _mocks.RolePermissionRepository.BulkUpdateAsync(Arg.Any<List<CreateOrUpdateRolePermissionDto>>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<List<CreateOrUpdateRolePermissionDto>>().Select(x => new RolePermission { Id = x.Id.Value, RoleId = x.RoleId, PermissionId = x.PermissionId }).ToList());

            var result = await _service.BulkCreateOrUpdateAsync([creatingDto, duplicatedDto, updatingDto]);

            CollectionAssert.AreEqual(new List<int> { 20, MockRolePermissions.MemberRoleGetListId }, result.Select(x => x.Id).ToList());
            await _mocks.RolePermissionRepository.Received(1).FilterNotExistingForCreateAsync(Arg.Is<List<CreateOrUpdateRolePermissionDto>>(x => x.Count == 2 && x.Contains(creatingDto) && x.Contains(duplicatedDto)), Arg.Any<CancellationToken>());
            await _mocks.RolePermissionRepository.Received(1).FilterNotExistingForUpdateAsync(Arg.Is<List<CreateOrUpdateRolePermissionDto>>(x => x.Count == 1 && x[0] == updatingDto), Arg.Any<CancellationToken>());
            await _mocks.RolePermissionRepository.Received(1).GetNotExistingIdListAsync(Arg.Is<List<int>>(x => x.SequenceEqual(new[] { MockRolePermissions.MemberRoleGetListId })), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await AssertRolePermissionChangeSentAsync(20, EntityChangeAction.Created);
            await AssertRolePermissionChangeSentAsync(MockRolePermissions.MemberRoleGetListId, EntityChangeAction.Updated);
        }

        [TestMethod]
        public async Task BulkCreateOrUpdateAsyncFailsForAMissingIdWithoutCommitting()
        {
            var updatingDto = new CreateOrUpdateRolePermissionDto { Id = MockRolePermissions.MissingId, RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetId };
            _mocks.RolePermissionRepository.FilterNotExistingForUpdateAsync(Arg.Any<List<CreateOrUpdateRolePermissionDto>>(), Arg.Any<CancellationToken>()).Returns([updatingDto]);
            _mocks.RolePermissionRepository.GetNotExistingIdListAsync(Arg.Any<List<int>>(), Arg.Any<CancellationToken>()).Returns([MockRolePermissions.MissingId]);

            var exception = await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.BulkCreateOrUpdateAsync([updatingDto]));

            StringAssert.Contains(exception.Message, MockRolePermissions.MissingId.ToString(CultureInfo.InvariantCulture));
            await _mocks.RolePermissionRepository.DidNotReceiveWithAnyArgs().BulkUpdateAsync(default(List<CreateOrUpdateRolePermissionDto>), CancellationToken.None);
            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
        }

        [TestMethod]
        public async Task BulkCreateOrUpdateAsyncWithAnEmptyListOnlyCommits()
        {
            var result = await _service.BulkCreateOrUpdateAsync([]);

            Assert.IsEmpty(result);
            await _mocks.RolePermissionRepository.DidNotReceiveWithAnyArgs().FilterNotExistingForCreateAsync(null, CancellationToken.None);
            await _mocks.RolePermissionRepository.DidNotReceiveWithAnyArgs().FilterNotExistingForUpdateAsync(null, CancellationToken.None);
        }

        [TestMethod]
        public async Task AssignPermissionToRolesAsyncRemovesTheUnlistedRolesAndAddsTheNewOnesInOneTransaction()
        {
            _mocks.RolePermissionRepository.FilterNotExistingForCreateAsync(Arg.Any<List<CreateOrUpdateRolePermissionDto>>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<List<CreateOrUpdateRolePermissionDto>>().Where(x => x.RoleId != MockRoles.MemberId).ToList());

            await _service.AssignPermissionToRolesAsync(new AssignPermissionToRolesDto { PermissionId = MockPermissions.RoleGetListId, RoleIdList = [MockRoles.MemberId, MockRoles.HeroId] });

            await _mocks.PermissionRepository.Received(1).GetNotExistingIdListAsync(Arg.Is<List<short>>(x => x.SequenceEqual(new[] { MockPermissions.RoleGetListId })), Arg.Any<CancellationToken>());
            await _mocks.RolePermissionRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<RolePermission, bool>>>(x =>
                MockProjections.Matches(x, new RolePermission { PermissionId = MockPermissions.RoleGetListId, RoleId = MockRoles.AdminId })
                && !MockProjections.Matches(x, new RolePermission { PermissionId = MockPermissions.RoleGetListId, RoleId = MockRoles.MemberId })
                && !MockProjections.Matches(x, new RolePermission { PermissionId = MockPermissions.RoleGetListId, RoleId = MockRoles.HeroId })
                && !MockProjections.Matches(x, new RolePermission { PermissionId = MockPermissions.RoleGetId, RoleId = MockRoles.AdminId })), Arg.Any<CancellationToken>());
            await _mocks.RolePermissionRepository.Received(1).BulkCreateAsync(Arg.Is<List<CreateOrUpdateRolePermissionDto>>(x =>
                x.Count == 1 && x[0].RoleId == MockRoles.HeroId && x[0].PermissionId == MockPermissions.RoleGetListId), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task AssignPermissionToRolesAsyncNotifiesTheRemovedAndAddedAssignments()
        {
            _mocks.RolePermissionRepository.BulkDeleteAsync(Arg.Any<Expression<Func<RolePermission, bool>>>(), Arg.Any<CancellationToken>()).Returns([MockRolePermissions.AdminRoleGetListId]);
            _mocks.RolePermissionRepository.BulkCreateAsync(Arg.Any<List<CreateOrUpdateRolePermissionDto>>(), Arg.Any<CancellationToken>()).Returns([new RolePermission { Id = 30, RoleId = MockRoles.HeroId, PermissionId = MockPermissions.RoleGetListId }]);

            await _service.AssignPermissionToRolesAsync(new AssignPermissionToRolesDto { PermissionId = MockPermissions.RoleGetListId, RoleIdList = [MockRoles.MemberId, MockRoles.HeroId] });

            await AssertRolePermissionChangeSentAsync(MockRolePermissions.AdminRoleGetListId, EntityChangeAction.Deleted);
            await AssertRolePermissionChangeSentAsync(30, EntityChangeAction.Created);
        }

        [TestMethod]
        public async Task AssignPermissionToRolesAsyncIgnoresDuplicatedRoleIds()
        {
            await _service.AssignPermissionToRolesAsync(new AssignPermissionToRolesDto { PermissionId = MockPermissions.RoleGetId, RoleIdList = [MockRoles.HeroId, MockRoles.HeroId] });

            await _mocks.RoleRepository.Received(1).GetNotExistingIdListAsync(Arg.Is<List<short>>(x => x.SequenceEqual(new[] { MockRoles.HeroId })), Arg.Any<CancellationToken>());
            await _mocks.RolePermissionRepository.Received(1).FilterNotExistingForCreateAsync(Arg.Is<List<CreateOrUpdateRolePermissionDto>>(x => x.Count == 1), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task AssignPermissionToRolesAsyncWithAnEmptyListRemovesThePermissionFromEveryRole()
        {
            await _service.AssignPermissionToRolesAsync(new AssignPermissionToRolesDto { PermissionId = MockPermissions.RoleGetListId, RoleIdList = [] });

            await _mocks.RolePermissionRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<RolePermission, bool>>>(x =>
                MockProjections.Matches(x, new RolePermission { PermissionId = MockPermissions.RoleGetListId, RoleId = MockRoles.AdminId })
                && MockProjections.Matches(x, new RolePermission { PermissionId = MockPermissions.RoleGetListId, RoleId = MockRoles.MemberId })), Arg.Any<CancellationToken>());
            await _mocks.RolePermissionRepository.Received(1).BulkCreateAsync(Arg.Is<List<CreateOrUpdateRolePermissionDto>>(x => x.Count == 0), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task AssignPermissionToRolesAsyncFailsForAMissingPermissionWithoutAnyChange()
        {
            _mocks.PermissionRepository.GetNotExistingIdListAsync(Arg.Any<List<short>>(), Arg.Any<CancellationToken>()).Returns([MockPermissions.MissingId]);

            var exception = await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.AssignPermissionToRolesAsync(new AssignPermissionToRolesDto { PermissionId = MockPermissions.MissingId, RoleIdList = [MockRoles.AdminId] }));

            Assert.AreEqual(nameof(Permission), exception.Message);
            await AssertNoAssignmentChangeAsync();
        }

        [TestMethod]
        public async Task AssignPermissionToRolesAsyncFailsForAMissingRoleWithoutAnyChange()
        {
            _mocks.RoleRepository.GetNotExistingIdListAsync(Arg.Any<List<short>>(), Arg.Any<CancellationToken>()).Returns([MockRoles.MissingId]);

            var exception = await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.AssignPermissionToRolesAsync(new AssignPermissionToRolesDto { PermissionId = MockPermissions.RoleGetId, RoleIdList = [MockRoles.AdminId, MockRoles.MissingId] }));

            StringAssert.Contains(exception.Message, "[999]");
            await AssertNoAssignmentChangeAsync();
        }

        [TestMethod]
        public async Task AssignPermissionToRolesAsyncDoesNotCommitWhenSavingFails()
        {
            _mocks.RolePermissionRepository.BulkCreateAsync(Arg.Any<List<CreateOrUpdateRolePermissionDto>>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.AssignPermissionToRolesAsync(new AssignPermissionToRolesDto { PermissionId = MockPermissions.RoleGetId, RoleIdList = [MockRoles.HeroId] }));
            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await _mocks.Transaction.Received(1).DisposeAsync();
        }

        [TestMethod]
        public async Task AssignPermissionsToRoleAsyncRemovesTheUnlistedPermissionsAndAddsTheNewOnesInOneTransaction()
        {
            _mocks.RolePermissionRepository.FilterNotExistingForCreateAsync(Arg.Any<List<CreateOrUpdateRolePermissionDto>>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<List<CreateOrUpdateRolePermissionDto>>().Where(x => x.PermissionId != MockPermissions.RoleGetId).ToList());

            await _service.AssignPermissionsToRoleAsync(new AssignPermissionsToRoleDto { RoleId = MockRoles.AdminId, PermissionIdList = [MockPermissions.RoleGetId, MockPermissions.RoleGetListId, MockPermissions.RoleGetListId] });

            await _mocks.RoleRepository.Received(1).GetNotExistingIdListAsync(Arg.Is<List<short>>(x => x.SequenceEqual(new[] { MockRoles.AdminId })), Arg.Any<CancellationToken>());
            await _mocks.PermissionRepository.Received(1).GetNotExistingIdListAsync(Arg.Is<List<short>>(x => x.SequenceEqual(new[] { MockPermissions.RoleGetId, MockPermissions.RoleGetListId })), Arg.Any<CancellationToken>());
            await _mocks.RolePermissionRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<RolePermission, bool>>>(x =>
                MockProjections.Matches(x, new RolePermission { RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleDeleteId })
                && !MockProjections.Matches(x, new RolePermission { RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetId })
                && !MockProjections.Matches(x, new RolePermission { RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetListId })
                && !MockProjections.Matches(x, new RolePermission { RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleDeleteId })), Arg.Any<CancellationToken>());
            await _mocks.RolePermissionRepository.Received(1).BulkCreateAsync(Arg.Is<List<CreateOrUpdateRolePermissionDto>>(x =>
                x.Count == 1 && x[0].RoleId == MockRoles.AdminId && x[0].PermissionId == MockPermissions.RoleGetListId), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task AssignPermissionsToRoleAsyncWithAnEmptyListRemovesEveryPermissionOfTheRole()
        {
            await _service.AssignPermissionsToRoleAsync(new AssignPermissionsToRoleDto { RoleId = MockRoles.MemberId, PermissionIdList = [] });

            await _mocks.RolePermissionRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<RolePermission, bool>>>(x =>
                MockProjections.Matches(x, new RolePermission { RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetId })
                && MockProjections.Matches(x, new RolePermission { RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetListId })
                && !MockProjections.Matches(x, new RolePermission { RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetId })), Arg.Any<CancellationToken>());
            await _mocks.RolePermissionRepository.Received(1).BulkCreateAsync(Arg.Is<List<CreateOrUpdateRolePermissionDto>>(x => x.Count == 0), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task AssignPermissionsToRoleAsyncNotifiesTheRemovedAndAddedAssignments()
        {
            _mocks.RolePermissionRepository.BulkDeleteAsync(Arg.Any<Expression<Func<RolePermission, bool>>>(), Arg.Any<CancellationToken>()).Returns([MockRolePermissions.AdminRoleDeleteId]);
            _mocks.RolePermissionRepository.BulkCreateAsync(Arg.Any<List<CreateOrUpdateRolePermissionDto>>(), Arg.Any<CancellationToken>()).Returns([new RolePermission { Id = 40, RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetListId }]);

            await _service.AssignPermissionsToRoleAsync(new AssignPermissionsToRoleDto { RoleId = MockRoles.AdminId, PermissionIdList = [MockPermissions.RoleGetId, MockPermissions.RoleGetListId] });

            await AssertRolePermissionChangeSentAsync(MockRolePermissions.AdminRoleDeleteId, EntityChangeAction.Deleted);
            await AssertRolePermissionChangeSentAsync(40, EntityChangeAction.Created);
        }

        [TestMethod]
        public async Task AssignPermissionsToRoleAsyncFailsForAMissingRoleWithoutAnyChange()
        {
            _mocks.RoleRepository.GetNotExistingIdListAsync(Arg.Any<List<short>>(), Arg.Any<CancellationToken>()).Returns([MockRoles.MissingId]);

            var exception = await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.AssignPermissionsToRoleAsync(new AssignPermissionsToRoleDto { RoleId = MockRoles.MissingId, PermissionIdList = [MockPermissions.RoleGetId] }));

            Assert.AreEqual(nameof(Role), exception.Message);
            await AssertNoAssignmentChangeAsync();
            await AssertNoRolePermissionChangeSentAsync();
        }

        [TestMethod]
        public async Task AssignPermissionsToRoleAsyncFailsForAMissingPermissionWithoutAnyChange()
        {
            _mocks.PermissionRepository.GetNotExistingIdListAsync(Arg.Any<List<short>>(), Arg.Any<CancellationToken>()).Returns([MockPermissions.MissingId]);

            var exception = await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.AssignPermissionsToRoleAsync(new AssignPermissionsToRoleDto { RoleId = MockRoles.AdminId, PermissionIdList = [MockPermissions.RoleGetId, MockPermissions.MissingId] }));

            StringAssert.Contains(exception.Message, "[999]");
            await AssertNoAssignmentChangeAsync();
        }

        [TestMethod]
        public async Task AssignPermissionsToRoleAsyncDoesNotCommitWhenSavingFails()
        {
            _mocks.RolePermissionRepository.BulkCreateAsync(Arg.Any<List<CreateOrUpdateRolePermissionDto>>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.AssignPermissionsToRoleAsync(new AssignPermissionsToRoleDto { RoleId = MockRoles.AdminId, PermissionIdList = [MockPermissions.RoleGetListId] }));
            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await _mocks.Transaction.Received(1).DisposeAsync();
            await AssertNoRolePermissionChangeSentAsync();
        }

        [TestMethod]
        public async Task DeleteAsyncDeletesTheRolePermission()
        {
            _mocks.RolePermissionRepository.DeleteAsync(MockRolePermissions.AdminRoleGetId, Arg.Any<CancellationToken>()).Returns(true);

            await _service.DeleteAsync(MockRolePermissions.AdminRoleGetId);

            await AssertRolePermissionChangeSentAsync(MockRolePermissions.AdminRoleGetId, EntityChangeAction.Deleted);
        }

        [TestMethod]
        public async Task DeleteAsyncFailsForAMissingRolePermission()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.DeleteAsync(MockRolePermissions.MissingId));
            await AssertNoRolePermissionChangeSentAsync();
        }

        [TestMethod]
        public async Task DeleteAsyncFailsWhenTheRepositoryThrows()
        {
            _mocks.RolePermissionRepository.DeleteAsync(MockRolePermissions.AdminRoleGetId, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.DeleteAsync(MockRolePermissions.AdminRoleGetId));
        }

        private async Task AssertRolePermissionChangeSentAsync(int rolePermissionId, EntityChangeAction action)
        {
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(RolePermission)), Realtime.Method.EntityChange(nameof(RolePermission)),
                Arg.Is<EntityChangeDto<int>>(x => x.EntityId == rolePermissionId && x.Action == action), Arg.Any<CancellationToken>());
        }

        private async Task AssertNoRolePermissionChangeSentAsync()
        {
            await _mocks.RealtimeNotifier.DidNotReceiveWithAnyArgs().SendAsync<EntityChangeDto<int>>(null, null, null, CancellationToken.None);
        }

        private async Task AssertNoAssignmentChangeAsync()
        {
            await _mocks.RolePermissionRepository.DidNotReceiveWithAnyArgs().BeginTransactionAsync(CancellationToken.None);
            await _mocks.RolePermissionRepository.DidNotReceiveWithAnyArgs().BulkDeleteAsync(null);
            await _mocks.RolePermissionRepository.DidNotReceiveWithAnyArgs().BulkCreateAsync(default(List<CreateOrUpdateRolePermissionDto>), CancellationToken.None);
        }
    }
}
