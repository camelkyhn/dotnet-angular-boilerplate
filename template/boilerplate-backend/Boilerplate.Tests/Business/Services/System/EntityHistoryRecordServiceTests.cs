using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.EntityHistoryRecords;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Services.System
{
    [TestClass]
    public sealed class EntityHistoryRecordServiceTests
    {
        private ServiceMocks _mocks;
        private EntityHistoryRecordService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _mocks.PermissionManager.IsGrantedAsync(_mocks.CurrentUser, Permissions.IdentityUserGet).Returns(true);
            _service = _mocks.CreateEntityHistoryRecordService();
        }

        [TestMethod]
        public async Task GetListAsyncReturnsTheEntityHistoryRecordsWithTheUserWhoMadeTheChange()
        {
            var filter = new EntityHistoryRecordFilterDto { EntityName = nameof(User), EntityId = "2", IsAllData = true };
            var records = new List<GetEntityHistoryRecordForViewDto>
            {
                new() { EntityHistoryRecord = new EntityHistoryRecordDto { Id = 2, EntityName = nameof(User), EntityId = "2", EntityChangeAction = EntityChangeAction.Updated, UserId = MockUsers.AdminId } },
                new() { EntityHistoryRecord = new EntityHistoryRecordDto { Id = 1, EntityName = nameof(User), EntityId = "2", EntityChangeAction = EntityChangeAction.Created } }
            };
            var imageFileRecordId = Guid.NewGuid();
            _mocks.EntityHistoryRecordRepository.GetListAsSelectedAsync(filter, Arg.Any<Expression<Func<EntityHistoryRecord, GetEntityHistoryRecordForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    filter.TotalCount = records.Count;
                    return records;
                });
            _mocks.UserRepository.GetAuditorListAsync(Arg.Is<IReadOnlyCollection<int>>(x => x.SequenceEqual(new[] { MockUsers.AdminId })), Arg.Any<CancellationToken>())
                .Returns([new EntityAuditorForViewDto { Id = MockUsers.AdminId, FullName = "Admin User", ImageFileRecordId = imageFileRecordId }]);

            var result = await _service.GetListAsync(filter);

            CollectionAssert.AreEqual(records, result.Items);
            Assert.AreEqual(2, result.Pagination.TotalCount);
            Assert.AreEqual("Admin User", records[0].UserFullName);
            Assert.AreEqual(imageFileRecordId, records[0].UserImageFileRecordId);
            Assert.IsNull(records[1].UserFullName);
            Assert.IsNull(records[1].UserImageFileRecordId);
        }

        [TestMethod]
        public async Task GetListAsyncReturnsAnEmptyListForAnUntrackedEntityWithoutQuerying()
        {
            var result = await _service.GetListAsync(new EntityHistoryRecordFilterDto { EntityName = nameof(Role), EntityId = "1", IsAllData = true });

            Assert.IsEmpty(result.Items);
            await _mocks.EntityHistoryRecordRepository.DidNotReceiveWithAnyArgs().GetListAsSelectedAsync(default, default(Expression<Func<EntityHistoryRecord, GetEntityHistoryRecordForViewDto>>));
        }

        [TestMethod]
        public async Task GetListAsyncReturnsForbiddenWithoutQueryingWhenTheEntityReadPermissionIsMissing()
        {
            _mocks.PermissionManager.IsGrantedAsync(_mocks.CurrentUser, Permissions.IdentityUserGet).Returns(false);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.GetListAsync(new EntityHistoryRecordFilterDto { EntityName = nameof(User), EntityId = "2", IsAllData = true }));

            Assert.AreEqual(Errors.ForbiddenRequest, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status403Forbidden, exception.StatusCode);
            await _mocks.EntityHistoryRecordRepository.DidNotReceiveWithAnyArgs().GetListAsSelectedAsync(default, default(Expression<Func<EntityHistoryRecord, GetEntityHistoryRecordForViewDto>>));
        }
    }
}