using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.System.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Boilerplate.Storage.Stores
{
    public interface IFileStore
    {
        Task WriteAsync(Guid id, byte[] content, CancellationToken cancellationToken = default);

        Task<byte[]> ReadAsync(Guid id, CancellationToken cancellationToken = default);

        void Delete(Guid id);
    }

    [SingletonDependency]
    public class FileStore : IFileStore
    {
        private const int DirectoryNameLength = 2;
        private const string TemporaryExtension = ".tmp";

        private readonly string _rootPath;

        public FileStore(IOptions<FileStorageOptions> options, IHostEnvironment hostEnvironment)
        {
            var rootPath = options.Value.RootPath;
            if (string.IsNullOrWhiteSpace(rootPath))
            {
                throw new InvalidOperationException($"The '{FileStorageOptions.FileStorage}:{nameof(FileStorageOptions.RootPath)}' setting is required.");
            }

            _rootPath = Path.GetFullPath(rootPath, hostEnvironment.ContentRootPath);
        }

        public async Task WriteAsync(Guid id, byte[] content, CancellationToken cancellationToken = default)
        {
            var path = GetPath(id);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + TemporaryExtension;
            try
            {
                await File.WriteAllBytesAsync(temporaryPath, content, cancellationToken);
                File.Move(temporaryPath, path);
            }
            finally
            {
                File.Delete(temporaryPath);
            }
        }

        public async Task<byte[]> ReadAsync(Guid id, CancellationToken cancellationToken = default)
        {
            try
            {
                return await File.ReadAllBytesAsync(GetPath(id), cancellationToken);
            }
            catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
            {
                return null;
            }
        }

        public void Delete(Guid id)
        {
            try
            {
                File.Delete(GetPath(id));
            }
            catch (DirectoryNotFoundException)
            {
            }
        }

        private string GetPath(Guid id)
        {
            var name = id.ToString("N");
            return Path.Combine(_rootPath, name[^DirectoryNameLength..], name);
        }
    }
}