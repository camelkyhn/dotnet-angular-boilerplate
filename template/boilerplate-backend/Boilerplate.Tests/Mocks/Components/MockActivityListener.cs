using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Tests.Mocks.Components
{
    public sealed class MockActivityListener : IDisposable
    {
        private readonly ActivityListener _listener;
        private readonly ConcurrentQueue<Activity> _activities = new();

        public MockActivityListener()
        {
            _listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == Telemetry.SourceName,
                Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = _activities.Enqueue
            };
            ActivitySource.AddActivityListener(_listener);
        }

        public List<Activity> GetActivities(ActivityTraceId traceId)
        {
            return _activities.Where(x => x.TraceId == traceId).ToList();
        }

        public void Dispose()
        {
            _listener.Dispose();
        }
    }
}