using System;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Dtos.System.FileRecords;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Services.System
{
    [TestClass]
    public sealed class FileRecordServiceTests
    {
        [TestMethod]
        public async Task GetFileContentAsyncReturnsTheNameTypeAndContentOfTheFile()
        {
            var mocks = new ServiceMocks();
            var file = new FileRecord { Id = Guid.NewGuid(), Name = "mira.webp", ContentType = "image/webp", ContentLength = 2 };
            mocks.FileStore.Files[file.Id] = [1, 2];
            mocks.FileRecordRepository.GetAsSelectedAsync(file.Id, Arg.Any<Expression<Func<FileRecord, FileContentDto>>>(), Arg.Any<CancellationToken>())
                .Returns(MockProjections.Project<FileRecord, FileContentDto>(file));

            var result = await mocks.CreateFileRecordService().GetFileContentAsync(file.Id);

            Assert.AreEqual("mira.webp", result.Name);
            Assert.AreEqual("image/webp", result.ContentType);
            CollectionAssert.AreEqual(new byte[] { 1, 2 }, result.Content);
        }

        [TestMethod]
        public async Task GetFileContentAsyncReturnsNullWhenTheStoredFileIsMissing()
        {
            var mocks = new ServiceMocks();
            var file = new FileRecord { Id = Guid.NewGuid(), Name = "mira.webp", ContentType = "image/webp", ContentLength = 2 };
            mocks.FileRecordRepository.GetAsSelectedAsync(file.Id, Arg.Any<Expression<Func<FileRecord, FileContentDto>>>(), Arg.Any<CancellationToken>())
                .Returns(MockProjections.Project<FileRecord, FileContentDto>(file));

            var fileContent = await mocks.CreateFileRecordService().GetFileContentAsync(file.Id);
            Assert.IsNull(fileContent);
        }

        [TestMethod]
        public async Task GetFileContentAsyncReturnsNullForAMissingFile()
        {
            var fileContent = await new ServiceMocks().CreateFileRecordService().GetFileContentAsync(Guid.NewGuid());
            Assert.IsNull(fileContent);
        }
    }
}