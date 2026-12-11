using System.Net;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Worker.Options;
using Microsoft.Extensions.Options;

namespace Boilerplate.Worker.Services
{
    public interface IMailService
    {
        Task SendMailAsync(MailDto mailDto, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class MailService : IMailService
    {
        private readonly SmtpOptions _smtpOptions;

        public MailService(IOptions<SmtpOptions> smtpOptions)
        {
            _smtpOptions = smtpOptions.Value;
        }

        public async Task SendMailAsync(MailDto mailDto, CancellationToken cancellationToken = default)
        {
            using var smtpClient = GetSmtpClient();
            using var mailMessage = new MailMessage(GetFromAddress(), string.Join(",", mailDto.ToEmailAddressList));
            mailMessage.Body = mailDto.Message;
            mailMessage.Subject = mailDto.Subject;
            mailMessage.IsBodyHtml = !mailDto.IsBodyPlainText;
            await smtpClient.SendMailAsync(mailMessage, cancellationToken);
        }

        private string GetFromAddress()
        {
            return string.IsNullOrWhiteSpace(_smtpOptions.FromAddress) ? _smtpOptions.Username : _smtpOptions.FromAddress;
        }

        private SmtpClient GetSmtpClient()
        {
            var smtpClient = new SmtpClient
            {
                Host = _smtpOptions.Host,
                Port = _smtpOptions.Port,
                EnableSsl = _smtpOptions.EnableSsl
            };
            if (!string.IsNullOrWhiteSpace(_smtpOptions.Username))
            {
                smtpClient.Credentials = new NetworkCredential(_smtpOptions.Username, _smtpOptions.Password);
            }

            return smtpClient;
        }
    }
}