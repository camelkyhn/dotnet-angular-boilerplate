using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.System;
#if ANNOUNCEMENTS
using Boilerplate.Middleware.Enums.System;
#endif
using Boilerplate.Storage;
using Boilerplate.Storage.Extensions;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Worker.Diagnostics;
using Boilerplate.Worker.Jobs;
using Boilerplate.Worker.Options;
using Boilerplate.Worker.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Worker.Jobs
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class OutboxMailJobTests : PostgreSqlRepositoryTestBase, IDisposable
    {
        private const int BatchSize = 2;
        private const int MaxAttemptCount = 3;

        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan ClaimDuration = TimeSpan.FromMinutes(5);
        private static readonly string[] Subjects = ["First", "Second", "Third"];

        private readonly MockSmtpServer _smtpServer = new();
        private readonly MockJobMetrics _metrics = new();
        private MockTimeProvider _timeProvider;
        private MockLogger<OutboxMailJob> _logger;

        private DateTime Now => _timeProvider.UtcNow.UtcDateTime;

        [TestInitialize]
        public void InitializeJob()
        {
            _timeProvider = new MockTimeProvider();
            _logger = new MockLogger<OutboxMailJob>();
        }

        public void Dispose()
        {
            _smtpServer.Dispose();
            _metrics.Dispose();
        }

        [TestMethod]
        public async Task RunAsyncSendsEveryDueMailAndMarksItSent()
        {
            await QueueAsync(Subjects);

            await CreateJob(Context, _smtpServer.CreateOptions()).RunAsync(default);

            CollectionAssert.AreEquivalent(Subjects, _smtpServer.Messages.Select(GetSubject).ToArray());
            var outboxMails = await GetOutboxMailsAsync();
            foreach (var outboxMail in outboxMails)
            {
                Assert.AreEqual(Now, outboxMail.SentTime);
                Assert.AreEqual(1, outboxMail.AttemptCount);
                Assert.IsNull(outboxMail.FailureTime);
                Assert.IsNull(outboxMail.LastError);
            }

            Assert.IsEmpty(_logger.Entries);
            Assert.AreEqual(Subjects.Length, _metrics.GetTotal(JobMetrics.SentOutboxMailsName));
        }

        [TestMethod]
        public async Task RunAsyncLeavesTheMailsThatAreNotDueYet()
        {
            await QueueAsync(Now.AddMinutes(1), "Later");

            await CreateJob(Context, _smtpServer.CreateOptions()).RunAsync(default);

            Assert.IsEmpty(_smtpServer.Messages);
            var outboxMails = await GetOutboxMailsAsync();
            var outboxMail = outboxMails.Single();
            Assert.AreEqual(0, outboxMail.AttemptCount);
            Assert.IsNull(outboxMail.SentTime);
        }

        [TestMethod]
        public async Task RunAsyncRetriesAFailedMailWithAGrowingDelay()
        {
            await QueueAsync("Retried");
            var job = CreateJob(Context, MockSmtpServer.CreateUnreachableOptions());

            await job.RunAsync(default);

            var outboxMails = await GetOutboxMailsAsync();
            var outboxMail = outboxMails.Single();
            Assert.AreEqual(1, outboxMail.AttemptCount);
            Assert.AreEqual(Now + RetryDelay, outboxMail.NextAttemptTime);
            Assert.IsNotNull(outboxMail.LastError);
            Assert.IsNull(outboxMail.SentTime);
            Assert.AreEqual(LogLevel.Warning, _logger.Entries.Single().Level);

            _timeProvider.UtcNow += RetryDelay;
            await job.RunAsync(default);

            outboxMails = await GetOutboxMailsAsync();
            outboxMail = outboxMails.Single();
            Assert.AreEqual(2, outboxMail.AttemptCount);
            Assert.AreEqual(Now + RetryDelay * 2, outboxMail.NextAttemptTime);
            Assert.AreEqual(2, _metrics.GetTotal(JobMetrics.RetriedOutboxMailsName));
            Assert.AreEqual(0, _metrics.GetTotal(JobMetrics.SentOutboxMailsName));
        }

        [TestMethod]
        public async Task RunAsyncGivesUpAMailAfterTheMaximumAttemptCount()
        {
            await QueueAsync("Lost");
            var job = CreateJob(Context, MockSmtpServer.CreateUnreachableOptions());

            for (var attempt = 0; attempt < MaxAttemptCount + 1; attempt++)
            {
                await job.RunAsync(default);
                _timeProvider.UtcNow += TimeSpan.FromHours(1);
            }

            var outboxMails = await GetOutboxMailsAsync();
            var outboxMail = outboxMails.Single();
            Assert.AreEqual(MaxAttemptCount, outboxMail.AttemptCount);
            Assert.IsNotNull(outboxMail.FailureTime);
            Assert.IsNotNull(outboxMail.LastError);
            Assert.IsNull(outboxMail.SentTime);
            Assert.AreEqual(LogLevel.Error, _logger.Entries.Last().Level);
            Assert.HasCount(MaxAttemptCount, _logger.Entries);
            Assert.AreEqual(MaxAttemptCount - 1, _metrics.GetTotal(JobMetrics.RetriedOutboxMailsName));
            Assert.AreEqual(1, _metrics.GetTotal(JobMetrics.FailedOutboxMailsName));
        }

        [TestMethod]
        public async Task SendingAMailContinuesTheTraceOfTheRequestThatQueuedIt()
        {
            using var listener = new MockActivityListener();
            var request = new ActivityContext(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);
            await QueueTracedAsync(ToTraceParent(request), "Traced");

            await CreateJob(Context, _smtpServer.CreateOptions()).RunAsync(default);

            var activity = listener.GetActivities(request.TraceId).Single();
            Assert.AreEqual(JobActivities.SendOutboxMail, activity.DisplayName);
            Assert.AreEqual(ActivityKind.Consumer, activity.Kind);
            Assert.AreEqual(request.SpanId, activity.ParentSpanId);
            Assert.AreNotEqual(ActivityStatusCode.Error, activity.Status);
        }

        [TestMethod]
        public async Task AFailedSendingIsRecordedAsAnErrorInTheTrace()
        {
            using var listener = new MockActivityListener();
            var request = new ActivityContext(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);
            await QueueTracedAsync(ToTraceParent(request), "Failing");

            await CreateJob(Context, MockSmtpServer.CreateUnreachableOptions()).RunAsync(default);

            var activity = listener.GetActivities(request.TraceId).Single();
            Assert.AreEqual(ActivityStatusCode.Error, activity.Status);
            Assert.IsNotEmpty(activity.Events);
        }

        [TestMethod]
        public async Task AMailClaimedByAStoppedWorkerIsSentAfterTheClaimExpires()
        {
            await QueueAsync("Claimed");
            await new OutboxMailRepository(Context, MockMapper.Create(Session)).ClaimDueAsync(Now, Now + ClaimDuration, BatchSize);
            var job = CreateJob(Context, _smtpServer.CreateOptions());

            await job.RunAsync(default);
            Assert.IsEmpty(_smtpServer.Messages);

            _timeProvider.UtcNow += ClaimDuration;
            await job.RunAsync(default);

            Assert.AreEqual("Claimed", GetSubject(_smtpServer.Messages.Single()));
            var outboxMails = await GetOutboxMailsAsync();
            Assert.AreEqual(2, outboxMails.Single().AttemptCount);
        }

        [TestMethod]
        public async Task WorkersRunningTogetherSendEveryMailOnce()
        {
            var subjects = Enumerable.Range(1, 12).Select(x => $"Mail {x}").ToArray();
            await QueueAsync(subjects);
            var connectionString = Context.Database.GetConnectionString();
            var contexts = Enumerable.Range(0, 3).Select(_ => CreateContext(connectionString)).ToArray();

            await Task.WhenAll(contexts.Select(context => Task.Run(() => CreateJob(context, _smtpServer.CreateOptions()).RunAsync(default))));

            CollectionAssert.AreEquivalent(subjects, _smtpServer.Messages.Select(GetSubject).ToArray());
            var outboxMails = await GetOutboxMailsAsync();
            Assert.IsTrue(outboxMails.All(x => x.SentTime != null && x.AttemptCount == 1));
            foreach (var context in contexts)
            {
                await context.DisposeAsync();
            }
        }

#if ANNOUNCEMENTS
        [TestMethod]
        public async Task RunAsyncSendsTheMailOfAnAnnouncementWithItsSubjectAndBody()
        {
            var announcement = new Announcement
            {
                Title = "Maintenance",
                Content = "<p>Planned work</p>",
                Summary = "Planned work",
                Status = AnnouncementStatus.Sent,
                EmailSubject = "Announcement subject",
                EmailBody = "<p>Announcement body</p>"
            };
            Context.Announcements.Add(announcement);
            await Context.SaveChangesAsync();
            Context.OutboxMails.Add(new OutboxMail { ToEmailAddressList = ["mira@boilerplate.test"], AnnouncementId = announcement.Id, CreationTime = Now, NextAttemptTime = Now });
            await Context.SaveChangesAsync();
            Context.ChangeTracker.Clear();

            await CreateJob(Context, _smtpServer.CreateOptions()).RunAsync(default);

            var message = _smtpServer.Messages.Single();
            Assert.AreEqual("Announcement subject", GetSubject(message));
            StringAssert.Contains(message.Data, "Announcement body");
            var outboxMails = await GetOutboxMailsAsync();
            var outboxMail = outboxMails.Single();
            Assert.AreEqual(Now, outboxMail.SentTime);
            Assert.IsNull(outboxMail.Subject);
            Assert.IsNull(outboxMail.Body);
        }

#endif
        private OutboxMailJob CreateJob(DatabaseContext context, SmtpOptions smtpOptions)
        {
            var options = Options.Create(new OutboxMailJobOptions
            {
                Interval = TimeSpan.FromSeconds(1),
                BatchSize = BatchSize,
                MaxAttemptCount = MaxAttemptCount,
                RetryDelay = RetryDelay,
                ClaimDuration = ClaimDuration
            });
            return new OutboxMailJob(new OutboxMailRepository(context, MockMapper.Create(Session)), new MailService(Options.Create(smtpOptions)), options, _metrics.Metrics, _timeProvider, _logger);
        }

        private DatabaseContext CreateContext(string connectionString)
        {
            var optionsBuilder = new DbContextOptionsBuilder<DatabaseContext>();
            optionsBuilder.UseNpgsql(connectionString).AddDatabaseInterceptors();
            var context = new DatabaseContext(optionsBuilder.Options);
            context.Initialize(Session, _timeProvider);
            return context;
        }

        private Task QueueAsync(params string[] subjects)
        {
            return QueueAsync(Now, subjects);
        }

        private Task QueueAsync(DateTime nextAttemptTime, params string[] subjects)
        {
            return QueueAsync(nextAttemptTime, null, subjects);
        }

        private Task QueueTracedAsync(string traceParent, string subject)
        {
            return QueueAsync(Now, traceParent, [subject]);
        }

        private async Task QueueAsync(DateTime nextAttemptTime, string traceParent, string[] subjects)
        {
            Context.OutboxMails.AddRange(subjects.Select(subject => new OutboxMail
            {
                ToEmailAddressList = ["mira@boilerplate.test"],
                Subject = subject,
                Body = "Hello",
                CreationTime = Now,
                NextAttemptTime = nextAttemptTime,
                TraceParent = traceParent
            }));
            await Context.SaveChangesAsync();
            Context.ChangeTracker.Clear();
        }

        private async Task<List<OutboxMail>> GetOutboxMailsAsync()
        {
            return await Context.OutboxMails.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
        }

        private static string ToTraceParent(ActivityContext context)
        {
            return $"00-{context.TraceId}-{context.SpanId}-01";
        }

        private static string GetSubject(MockSmtpMessage message)
        {
            return message.Data.Split('\n').Select(line => line.TrimEnd('\r')).Single(line => line.StartsWith("Subject: ", StringComparison.Ordinal))["Subject: ".Length..];
        }
    }
}