using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Worker.Jobs;
using Boilerplate.Worker.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Worker.Services
{
    [TestClass]
    public sealed class RecurringJobServiceTests
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        [TestMethod]
        public async Task TheJobRunsAgainInANewScopeAfterAFailure()
        {
            var recorder = new JobRecorder(3, TimeSpan.FromMilliseconds(10), true);
            var logger = new MockLogger<RecurringJobService<RecordingJob>>();
            using var service = CreateService(recorder, logger);

            await service.StartAsync(CancellationToken.None);
            await recorder.Completion.WaitAsync(Timeout);
            await service.StopAsync(CancellationToken.None);

            Assert.IsGreaterThanOrEqualTo(3, recorder.Jobs.Count);
            Assert.AreEqual(recorder.Jobs.Count, recorder.Jobs.Distinct().Count());
            var entry = logger.Entries.Single();
            Assert.AreEqual(LogLevel.Error, entry.Level);
            StringAssert.Contains(entry.Message, nameof(RecordingJob));
            Assert.IsInstanceOfType<InvalidOperationException>(entry.Exception);
        }

        [TestMethod]
        public async Task StoppingTheServiceEndsTheWaitForTheNextRun()
        {
            var recorder = new JobRecorder(1, TimeSpan.FromHours(1), false);
            var logger = new MockLogger<RecurringJobService<RecordingJob>>();
            using var service = CreateService(recorder, logger);

            await service.StartAsync(CancellationToken.None);
            await recorder.Completion.WaitAsync(Timeout);
            await service.StopAsync(CancellationToken.None).WaitAsync(Timeout);

            Assert.IsTrue(service.ExecuteTask.IsCompletedSuccessfully);
            Assert.HasCount(1, recorder.Jobs);
        }

        private static RecurringJobService<RecordingJob> CreateService(JobRecorder recorder, ILogger<RecurringJobService<RecordingJob>> logger)
        {
            var services = new ServiceCollection();
            services.AddSingleton(recorder);
            services.AddScoped<RecordingJob>();
            var provider = services.BuildServiceProvider();
            return new RecurringJobService<RecordingJob>(provider.GetRequiredService<IServiceScopeFactory>(), TimeProvider.System, logger);
        }

        private sealed class JobRecorder(int expectedRunCount, TimeSpan interval, bool isFirstRunFailing)
        {
            private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public ConcurrentQueue<RecordingJob> Jobs { get; } = new();
            public TimeSpan Interval { get; } = interval;
            public bool IsFirstRunFailing { get; } = isFirstRunFailing;
            public Task Completion => _completion.Task;

            public void Record(RecordingJob job)
            {
                Jobs.Enqueue(job);
                if (Jobs.Count >= expectedRunCount)
                {
                    _completion.TrySetResult();
                }
            }
        }

        private sealed class RecordingJob(JobRecorder recorder) : IRecurringJob
        {
            public TimeSpan Interval => recorder.Interval;

            public Task RunAsync(CancellationToken cancellationToken)
            {
                var isFirstRun = recorder.Jobs.IsEmpty;
                recorder.Record(this);
                return isFirstRun && recorder.IsFirstRunFailing ? Task.FromException(new InvalidOperationException()) : Task.CompletedTask;
            }
        }
    }
}