using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Worker.Jobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Boilerplate.Worker.Services
{
    public sealed partial class RecurringJobService<TJob> : BackgroundService where TJob : IRecurringJob
    {
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<RecurringJobService<TJob>> _logger;

        public RecurringJobService(IServiceScopeFactory serviceScopeFactory, TimeProvider timeProvider, ILogger<RecurringJobService<TJob>> logger)
        {
            _serviceScopeFactory = serviceScopeFactory;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var interval = await RunOnceAsync(stoppingToken);
                try
                {
                    await Task.Delay(interval, _timeProvider, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        private async Task<TimeSpan> RunOnceAsync(CancellationToken stoppingToken)
        {
            await using var scope = _serviceScopeFactory.CreateAsyncScope();
            var job = scope.ServiceProvider.GetRequiredService<TJob>();
            try
            {
                await job.RunAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                LogJobFailed(typeof(TJob).Name, exception);
            }

            return job.Interval;
        }

        [LoggerMessage(Level = LogLevel.Error, Message = "The {JobName} job failed.")]
        private partial void LogJobFailed(string jobName, Exception exception);
    }
}