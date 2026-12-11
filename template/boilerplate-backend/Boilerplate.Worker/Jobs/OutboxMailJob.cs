using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Worker.Options;
using Boilerplate.Worker.Services;
using Boilerplate.Worker.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Boilerplate.Worker.Jobs
{
    public sealed partial class OutboxMailJob : IRecurringJob
    {
        private readonly IOutboxMailRepository _outboxMailRepository;
        private readonly IMailService _mailService;
        private readonly OutboxMailJobOptions _options;
        private readonly JobMetrics _metrics;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<OutboxMailJob> _logger;

        public OutboxMailJob(IOutboxMailRepository outboxMailRepository, IMailService mailService, IOptions<OutboxMailJobOptions> options, JobMetrics metrics, TimeProvider timeProvider, ILogger<OutboxMailJob> logger)
        {
            _outboxMailRepository = outboxMailRepository;
            _mailService = mailService;
            _options = options.Value;
            _metrics = metrics;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public TimeSpan Interval => _options.Interval;

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            List<OutboxMail> outboxMails;
            do
            {
                var now = GetUtcNow();
                outboxMails = await _outboxMailRepository.ClaimDueAsync(now, now + _options.ClaimDuration, _options.BatchSize, cancellationToken);
                foreach (var outboxMail in outboxMails)
                {
                    await SendAsync(outboxMail, cancellationToken);
                }
            } while (outboxMails.Count == _options.BatchSize);
        }

        private async Task SendAsync(OutboxMail outboxMail, CancellationToken cancellationToken)
        {
            using var activity = StartSendActivity(outboxMail);
            try
            {
                await _mailService.SendMailAsync(new MailDto
                {
                    ToEmailAddressList = outboxMail.ToEmailAddressList,
                    Subject = outboxMail.Subject,
                    Message = outboxMail.Body,
                    IsBodyPlainText = outboxMail.IsBodyPlainText
                }, cancellationToken);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                activity?.AddException(exception);
                activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
                await HandleFailureAsync(outboxMail, exception);
                return;
            }

            await _outboxMailRepository.MarkSentAsync(outboxMail.Id, GetUtcNow(), CancellationToken.None);
            _metrics.SentOutboxMails.Add(1);
        }

        private static Activity StartSendActivity(OutboxMail outboxMail)
        {
            ActivityContext.TryParse(outboxMail.TraceParent, null, true, out var parentContext);
            var activity = JobActivities.Source.StartActivity(JobActivities.SendOutboxMail, ActivityKind.Consumer, parentContext);
            activity?.SetTag(JobActivities.OutboxMailIdTag, outboxMail.Id);
            activity?.SetTag(JobActivities.OutboxMailAttemptTag, outboxMail.AttemptCount);
            return activity;
        }

        private async Task HandleFailureAsync(OutboxMail outboxMail, Exception exception)
        {
            var now = GetUtcNow();
            if (outboxMail.AttemptCount >= _options.MaxAttemptCount)
            {
                await _outboxMailRepository.MarkFailedAsync(outboxMail.Id, now, exception.Message, CancellationToken.None);
                _metrics.FailedOutboxMails.Add(1);
                LogMailFailed(outboxMail.Id, outboxMail.AttemptCount, exception);
                return;
            }

            var nextAttemptTime = now + _options.RetryDelay * Math.Pow(2, outboxMail.AttemptCount - 1);
            await _outboxMailRepository.RescheduleAsync(outboxMail.Id, nextAttemptTime, exception.Message, CancellationToken.None);
            _metrics.RetriedOutboxMails.Add(1);
            LogMailRescheduled(outboxMail.Id, nextAttemptTime, exception);
        }

        private DateTime GetUtcNow()
        {
            return _timeProvider.GetUtcNow().UtcDateTime;
        }

        [LoggerMessage(Level = LogLevel.Warning, Message = "The outbox mail {OutboxMailId} could not be sent and will be retried at {NextAttemptTime}.")]
        private partial void LogMailRescheduled(long outboxMailId, DateTime nextAttemptTime, Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = "The outbox mail {OutboxMailId} could not be sent after {AttemptCount} attempts and was given up.")]
        private partial void LogMailFailed(long outboxMailId, int attemptCount, Exception exception);
    }
}