using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using Boilerplate.Worker.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Boilerplate.Tests.Mocks.Components
{
    public sealed class MockJobMetrics : IDisposable
    {
        private readonly ServiceProvider _provider;
        private readonly MeterListener _listener = new();
        private readonly ConcurrentDictionary<string, long> _totals = new();

        public MockJobMetrics()
        {
            _provider = new ServiceCollection().AddMetrics().BuildServiceProvider();
            var meterFactory = _provider.GetRequiredService<IMeterFactory>();
            _listener.InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Scope == meterFactory)
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            };
            _listener.SetMeasurementEventCallback<long>((instrument, value, _, _) => _totals.AddOrUpdate(instrument.Name, value, (_, total) => total + value));
            _listener.Start();
            Metrics = new JobMetrics(meterFactory);
        }

        public JobMetrics Metrics { get; }

        public long GetTotal(string name)
        {
            return _totals.GetValueOrDefault(name);
        }

        public void Dispose()
        {
            _listener.Dispose();
            _provider.Dispose();
        }
    }
}