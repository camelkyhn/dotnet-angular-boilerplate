using System;
using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Boilerplate.Tests.Mocks.Components
{
    public sealed class MockLogger<T> : ILogger<T>
    {
        public ConcurrentQueue<MockLogEntry> Entries { get; } = new();

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            Entries.Enqueue(new MockLogEntry(logLevel, formatter(state, exception), exception));
        }
    }

    public sealed record MockLogEntry(LogLevel Level, string Message, Exception Exception);
}
