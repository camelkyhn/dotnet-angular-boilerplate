using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Storage.Repositories.System;

namespace Boilerplate.Business.Managers.System
{
    public interface IOutboxMailManager
    {
        Task QueueAsync(MailDto mailDto, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class OutboxMailManager : IOutboxMailManager
    {
        private readonly IOutboxMailRepository _outboxMailRepository;
        private readonly TimeProvider _timeProvider;

        public OutboxMailManager(IOutboxMailRepository outboxMailRepository, TimeProvider timeProvider)
        {
            _outboxMailRepository = outboxMailRepository;
            _timeProvider = timeProvider;
        }

        public async Task QueueAsync(MailDto mailDto, CancellationToken cancellationToken = default)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            await _outboxMailRepository.CreateAsync(new OutboxMail
            {
                ToEmailAddressList = mailDto.ToEmailAddressList.ToList(),
                Subject = mailDto.Subject,
                Body = mailDto.Message,
                IsBodyPlainText = mailDto.IsBodyPlainText,
                CreationTime = now,
                NextAttemptTime = now,
                TraceParent = Activity.Current?.Id
            }, cancellationToken);
        }
    }
}