using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Managers.System
{
    [TestClass]
    public sealed class OutboxMailManagerTests
    {
        private static readonly string[] Recipients = ["mira@boilerplate.test", "lars@boilerplate.test"];

        [TestMethod]
        public async Task QueueAsyncStoresTheMailAsDueNow()
        {
            var repository = Substitute.For<IOutboxMailRepository>();
            var timeProvider = new MockTimeProvider();
            using var cancellationTokenSource = new CancellationTokenSource();

            await new OutboxMailManager(repository, timeProvider).QueueAsync(new MailDto
            {
                ToEmailAddressList = [.. Recipients],
                Subject = "Welcome",
                Message = "<b>Hello</b>",
                IsBodyPlainText = false
            }, cancellationTokenSource.Token);

            var now = timeProvider.UtcNow.UtcDateTime;
            await repository.Received(1).CreateAsync(Arg.Is<OutboxMail>(x =>
                x.ToEmailAddressList.SequenceEqual(Recipients)
                && x.Subject == "Welcome"
                && x.Body == "<b>Hello</b>"
                && !x.IsBodyPlainText
                && x.AttemptCount == 0
                && x.CreationTime == now
                && x.NextAttemptTime == now
                && x.SentTime == null
                && x.FailureTime == null
                && x.TraceParent == null), cancellationTokenSource.Token);
        }

        [TestMethod]
        public async Task QueueAsyncStoresTheTraceOfTheCurrentRequest()
        {
            var repository = Substitute.For<IOutboxMailRepository>();
            using var activity = new Activity("Request").SetIdFormat(ActivityIdFormat.W3C).Start();

            await new OutboxMailManager(repository, new MockTimeProvider()).QueueAsync(new MailDto
            {
                ToEmailAddressList = [.. Recipients],
                Subject = "Welcome",
                Message = "Hello"
            });

            await repository.Received(1).CreateAsync(Arg.Is<OutboxMail>(x => x.TraceParent == activity.Id), Arg.Any<CancellationToken>());
        }
    }
}