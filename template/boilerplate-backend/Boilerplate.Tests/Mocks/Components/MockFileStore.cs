using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Storage.Stores;

namespace Boilerplate.Tests.Mocks.Components
{
    public sealed class MockFileStore : IFileStore
    {
        public ConcurrentDictionary<Guid, byte[]> Files { get; } = new();

        public Task WriteAsync(Guid id, byte[] content, CancellationToken cancellationToken = default)
        {
            Files[id] = content;
            return Task.CompletedTask;
        }

        public Task<byte[]> ReadAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Files.TryGetValue(id, out var content) ? content : null);
        }

        public void Delete(Guid id)
        {
            Files.TryRemove(id, out _);
        }
    }
}