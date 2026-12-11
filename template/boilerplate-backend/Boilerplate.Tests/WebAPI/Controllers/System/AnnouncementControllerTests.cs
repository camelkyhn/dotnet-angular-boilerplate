using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Business.Constants;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.AnnouncementFileRecords;
using Boilerplate.Middleware.Dtos.System.Announcements;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Controllers.System;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Controllers.System
{
    [TestClass]
    public sealed class AnnouncementControllerTests
    {
        private const long Id = 42L;

        private ControllerMocks _mocks;
        private AnnouncementController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateAnnouncementController();
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string> { "Get", "GetList", "GetRecipientCount", "CreateOrUpdate", "UploadFileRecord", "Send", "Cancel", "SendTest", "Delete" },
                MockControllerActions.GetActionNames<AnnouncementController>());
        }

        [TestMethod]
        [DataRow(nameof(AnnouncementController.Get), "GET", "{id:long}", Permissions.SystemAnnouncementGet)]
        [DataRow(nameof(AnnouncementController.GetList), "GET", null, Permissions.SystemAnnouncementGetList)]
        [DataRow(nameof(AnnouncementController.GetRecipientCount), "GET", null, Permissions.SystemAnnouncementCreateOrUpdate)]
        [DataRow(nameof(AnnouncementController.CreateOrUpdate), "POST", null, Permissions.SystemAnnouncementCreateOrUpdate)]
        [DataRow(nameof(AnnouncementController.UploadFileRecord), "POST", null, Permissions.SystemAnnouncementCreateOrUpdate)]
        [DataRow(nameof(AnnouncementController.Send), "POST", "{id:long}", Permissions.SystemAnnouncementSend)]
        [DataRow(nameof(AnnouncementController.Cancel), "POST", "{id:long}", Permissions.SystemAnnouncementSend)]
        [DataRow(nameof(AnnouncementController.SendTest), "POST", "{id:long}", Permissions.SystemAnnouncementCreateOrUpdate)]
        [DataRow(nameof(AnnouncementController.Delete), "POST", "{id:long}", Permissions.SystemAnnouncementDelete)]
        public async Task EveryActionHasItsHttpMethodRouteAndPermission(string action, string httpMethod, string route, string permission)
        {
            Assert.AreEqual(httpMethod, MockControllerActions.GetHttpMethod<AnnouncementController>(action));
            Assert.AreEqual(route, MockControllerActions.GetRouteTemplate<AnnouncementController>(action));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<AnnouncementController>(action, permission);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        public void UploadFileRecordAcceptsAFormWithTheFileAndSomeRoom()
        {
            var action = MockControllerActions.GetAction<AnnouncementController>(nameof(AnnouncementController.UploadFileRecord));
            var sizeLimit = (RequestSizeLimitAttribute)Attribute.GetCustomAttribute(action, typeof(RequestSizeLimitAttribute));
            var formLimits = (RequestFormLimitsAttribute)Attribute.GetCustomAttribute(action, typeof(RequestFormLimitsAttribute));

            Assert.IsNotNull(sizeLimit);
            Assert.IsGreaterThan(FileRecords.MaximumAnnouncementFileLength, formLimits.MultipartBodyLengthLimit);
            Assert.HasCount(1, action.GetParameters()[0].GetCustomAttributes(typeof(FromFormAttribute), false));
        }

        [TestMethod]
        public void GetRecipientCountReadsTheAudienceFromTheQuery()
        {
            var action = MockControllerActions.GetAction<AnnouncementController>(nameof(AnnouncementController.GetRecipientCount));

            Assert.HasCount(1, action.GetParameters()[0].GetCustomAttributes(typeof(FromQueryAttribute), false));
        }

        [TestMethod]
        public async Task GetReturnsTheResultOfTheService()
        {
            var expected = new GetAnnouncementForViewDto();
            _mocks.AnnouncementService.GetAsync(Id, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.Get(Id, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task GetListReturnsTheResultOfTheService()
        {
            var filter = new AnnouncementFilterDto { Text = "Maintenance", Status = AnnouncementStatus.Sent };
            var expected = new PaginatedResult<GetAnnouncementForViewDto>();
            _mocks.AnnouncementService.GetListAsync(filter, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetList(filter, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task GetRecipientCountReturnsTheResultOfTheService()
        {
            var dto = new AnnouncementAudienceDto { AudienceType = AnnouncementAudienceType.Roles, RoleIdList = [1] };
            _mocks.AnnouncementService.GetRecipientCountAsync(dto, _mocks.CancellationToken).Returns(12);

            var result = await _controller.GetRecipientCount(dto, _mocks.CancellationToken);
            Assert.AreEqual(12, result);
        }

        [TestMethod]
        public async Task CreateOrUpdateReturnsTheResultOfTheService()
        {
            var dto = new CreateOrUpdateAnnouncementDto { Title = "Maintenance" };
            var expected = new AnnouncementDto();
            _mocks.AnnouncementService.CreateOrUpdateAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.CreateOrUpdate(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task UploadFileRecordReturnsTheResultOfTheService()
        {
            var dto = new UploadAnnouncementFileRecordDto { IsInline = true };
            var expected = new AnnouncementFileRecordDto();
            _mocks.AnnouncementService.UploadFileRecordAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.UploadFileRecord(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task SendReturnsTheResultOfTheService()
        {
            var expected = new GetAnnouncementForViewDto();
            _mocks.AnnouncementService.SendAsync(Id, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.Send(Id, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task CancelReturnsTheResultOfTheService()
        {
            var expected = new GetAnnouncementForViewDto();
            _mocks.AnnouncementService.CancelAsync(Id, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.Cancel(Id, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task SendTestCallsTheService()
        {
            await _controller.SendTest(Id, _mocks.CancellationToken);

            await _mocks.AnnouncementService.Received(1).SendTestAsync(Id, _mocks.CancellationToken);
        }

        [TestMethod]
        public async Task DeleteCallsTheService()
        {
            await _controller.Delete(Id, _mocks.CancellationToken);

            await _mocks.AnnouncementService.Received(1).DeleteAsync(Id, _mocks.CancellationToken);
        }
    }
}