using System;
using System.IO;
using System.Threading.Tasks;
using Boilerplate.Storage.Stores;
using Boilerplate.Middleware.System.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Storage.Stores
{
    [TestClass]
    public sealed class FileStoreTests
    {
        private string _contentRootPath;

        [TestInitialize]
        public void CreateContentRoot()
        {
            _contentRootPath = Path.Combine(Path.GetTempPath(), "boilerplate-file-storage-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_contentRootPath);
        }

        [TestCleanup]
        public void DeleteContentRoot()
        {
            Directory.Delete(_contentRootPath, true);
        }

        [TestMethod]
        public async Task WriteAsyncStoresTheContentUnderTheRootPathRelativeToTheContentRoot()
        {
            var store = CreateStore("files");
            var id = Guid.CreateVersion7();

            await store.WriteAsync(id, [1, 2, 3]);

            var name = id.ToString("N");
            var path = Path.Combine(_contentRootPath, "files", name[^2..], name);
            var bytes = await File.ReadAllBytesAsync(path);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, bytes);
            CollectionAssert.AreEqual(new[] { path }, Directory.GetFiles(Path.Combine(_contentRootPath, "files"), "*", SearchOption.AllDirectories));
        }

        [TestMethod]
        public async Task ReadAsyncReturnsTheStoredContentAndNullForAMissingFile()
        {
            var store = CreateStore(Path.Combine(_contentRootPath, "absolute"));
            var id = Guid.CreateVersion7();
            await store.WriteAsync(id, [4, 5]);

            var result = await store.ReadAsync(id);
            CollectionAssert.AreEqual(new byte[] { 4, 5 }, result);
            result = await store.ReadAsync(Guid.CreateVersion7());
            Assert.IsNull(result);
        }

        [TestMethod]
        public async Task WriteAsyncDoesNotReplaceAnExistingFile()
        {
            var store = CreateStore("files");
            var id = Guid.CreateVersion7();
            await store.WriteAsync(id, [1]);

            await Assert.ThrowsExactlyAsync<IOException>(() => store.WriteAsync(id, [2]));

            var result = await store.ReadAsync(id);
            CollectionAssert.AreEqual(new byte[] { 1 }, result);
            Assert.HasCount(1, Directory.GetFiles(Path.Combine(_contentRootPath, "files"), "*", SearchOption.AllDirectories));
        }

        [TestMethod]
        public async Task DeleteRemovesTheFileAndIgnoresAMissingOne()
        {
            var store = CreateStore("files");
            var id = Guid.CreateVersion7();
            await store.WriteAsync(id, [1]);

            store.Delete(id);
            store.Delete(id);
            store.Delete(Guid.CreateVersion7());

            var result = await store.ReadAsync(id);
            Assert.IsNull(result);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow(" ")]
        public void TheRootPathIsRequired(string rootPath)
        {
            var exception = Assert.ThrowsExactly<InvalidOperationException>(() => CreateStore(rootPath));

            Assert.AreEqual("The 'FileStorage:RootPath' setting is required.", exception.Message);
        }

        private FileStore CreateStore(string rootPath)
        {
            var hostEnvironment = Substitute.For<IHostEnvironment>();
            hostEnvironment.ContentRootPath.Returns(_contentRootPath);
            return new FileStore(Options.Create(new FileStorageOptions { RootPath = rootPath }), hostEnvironment);
        }
    }
}