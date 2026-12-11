using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Middleware.Dtos.System.FileRecords;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Controllers.System;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Controllers.System
{
    [TestClass]
    public sealed class FileRecordControllerTests
    {
        private static readonly Guid FileId = Guid.Parse("01968a5c-0000-7000-8000-000000000001");

        private ControllerMocks _mocks;
        private FileRecordController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateFileRecordController();
            _controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string> { "Get" }, MockControllerActions.GetActionNames<FileRecordController>());
        }

        [TestMethod]
        public void GetIsAnAnonymousGetWithTheIdInTheRoute()
        {
            Assert.AreEqual("GET", MockControllerActions.GetHttpMethod<FileRecordController>(nameof(FileRecordController.Get)));
            Assert.AreEqual("{id:guid}", MockControllerActions.GetRouteTemplate<FileRecordController>(nameof(FileRecordController.Get)));
            Assert.IsTrue(MockControllerActions.IsAnonymous<FileRecordController>(nameof(FileRecordController.Get)));
        }

        [TestMethod]
        public async Task GetReturnsAnImageInlineWithAnImmutableCacheAndNoSniffing()
        {
            var content = new byte[] { 1, 2, 3 };
            _mocks.FileRecordService.GetFileContentAsync(FileId, _mocks.CancellationToken).Returns(new FileContentDto { Name = "mira.webp", ContentType = "image/webp", Content = content });

            var result = await _controller.Get(FileId, _mocks.CancellationToken) as FileContentResult;

            Assert.IsNotNull(result);
            Assert.AreSame(content, result.FileContents);
            Assert.AreEqual("image/webp", result.ContentType);
            Assert.AreEqual(string.Empty, result.FileDownloadName);
            Assert.AreEqual(FileRecordController.ImmutableCacheControl, _controller.Response.Headers.CacheControl.ToString());
            Assert.AreEqual(FileRecordController.NoSniff, _controller.Response.Headers.XContentTypeOptions.ToString());
        }

        [TestMethod]
        public async Task GetReturnsAnotherFileAsADownload()
        {
            _mocks.FileRecordService.GetFileContentAsync(FileId, _mocks.CancellationToken).Returns(new FileContentDto { Name = "notes.html", ContentType = "text/html", Content = [60] });

            var result = await _controller.Get(FileId, _mocks.CancellationToken) as FileContentResult;

            Assert.IsNotNull(result);
            Assert.AreEqual("notes.html", result.FileDownloadName);
        }

        [TestMethod]
        public async Task GetReturnsNotFoundForAMissingFile()
        {
            var result = await _controller.Get(FileId, _mocks.CancellationToken);
            Assert.IsInstanceOfType<NotFoundResult>(result);
        }
    }
}