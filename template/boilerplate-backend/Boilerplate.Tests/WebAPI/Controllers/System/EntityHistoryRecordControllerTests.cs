using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.EntityHistoryRecords;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Controllers.System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Controllers.System
{
    [TestClass]
    public sealed class EntityHistoryRecordControllerTests
    {
        private ControllerMocks _mocks;
        private EntityHistoryRecordController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateEntityHistoryRecordController();
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string> { "GetList" }, MockControllerActions.GetActionNames<EntityHistoryRecordController>());
        }

        [TestMethod]
        public async Task GetListIsAGetWithTheEntityHistoryRecordListPermission()
        {
            Assert.AreEqual("GET", MockControllerActions.GetHttpMethod<EntityHistoryRecordController>(nameof(EntityHistoryRecordController.GetList)));
            Assert.IsNull(MockControllerActions.GetRouteTemplate<EntityHistoryRecordController>(nameof(EntityHistoryRecordController.GetList)));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<EntityHistoryRecordController>(nameof(EntityHistoryRecordController.GetList), Permissions.SystemEntityHistoryRecordGetList);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        public async Task GetListReturnsTheResultOfTheService()
        {
            var filter = new EntityHistoryRecordFilterDto { EntityName = "User", EntityId = "2", IsAllData = true };
            var expected = new PaginatedResult<GetEntityHistoryRecordForViewDto>();
            _mocks.EntityHistoryRecordService.GetListAsync(filter, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetList(filter, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }
    }
}