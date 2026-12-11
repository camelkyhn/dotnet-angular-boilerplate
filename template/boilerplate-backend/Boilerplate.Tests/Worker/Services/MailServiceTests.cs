using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Worker.Options;
using Boilerplate.Worker.Services;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Worker.Services
{
    [TestClass]
    public sealed class MailServiceTests : IDisposable
    {
        private readonly MockSmtpServer _smtpServer = new();

        public void Dispose()
        {
            _smtpServer.Dispose();
        }

        [TestMethod]
        public async Task SendMailAsyncSendsAnHtmlMailToEveryRecipient()
        {
            await CreateService(_smtpServer.CreateOptions()).SendMailAsync(new MailDto
            {
                ToEmailAddressList = ["mira@boilerplate.test", "lars@boilerplate.test"],
                Subject = "Welcome",
                Message = "<b>Hello</b>",
                IsBodyPlainText = false
            });

            var message = _smtpServer.Messages.Single();
            Assert.AreEqual(MockSmtpServer.Sender, message.From);
            CollectionAssert.AreEqual(new List<string> { "mira@boilerplate.test", "lars@boilerplate.test" }, message.Recipients);
            StringAssert.Contains(message.Data, "Subject: Welcome");
            StringAssert.Contains(message.Data, "Content-Type: text/html");
            StringAssert.Contains(message.Data, "<b>Hello</b>");
        }

        [TestMethod]
        public async Task SendMailAsyncSendsFromTheConfiguredAddressWithoutCredentials()
        {
            var options = _smtpServer.CreateOptions();
            options.Username = null;
            options.Password = null;
            options.FromAddress = "dungeon@boilerplate.test";

            await CreateService(options).SendMailAsync(new MailDto
            {
                ToEmailAddressList = ["mira@boilerplate.test"],
                Subject = "Welcome",
                Message = "Hello"
            });

            Assert.AreEqual("dungeon@boilerplate.test", _smtpServer.Messages.Single().From);
        }

        [TestMethod]
        public async Task SendMailAsyncSendsFromTheUserNameWithoutAConfiguredAddress()
        {
            var options = _smtpServer.CreateOptions();
            options.FromAddress = " ";

            await CreateService(options).SendMailAsync(new MailDto
            {
                ToEmailAddressList = ["mira@boilerplate.test"],
                Subject = "Welcome",
                Message = "Hello"
            });

            Assert.AreEqual(MockSmtpServer.Sender, _smtpServer.Messages.Single().From);
        }

        [TestMethod]
        public async Task SendMailAsyncSendsAPlainTextMail()
        {
            await CreateService(_smtpServer.CreateOptions()).SendMailAsync(new MailDto
            {
                ToEmailAddressList = ["mira@boilerplate.test"],
                Subject = "Notice",
                Message = "Plain hello",
                IsBodyPlainText = true
            });

            var message = _smtpServer.Messages.Single();
            StringAssert.Contains(message.Data, "Content-Type: text/plain");
            StringAssert.Contains(message.Data, "Plain hello");
        }

        [TestMethod]
        public async Task SendMailAsyncThrowsWhenTheServerCanNotBeReached()
        {
            var service = CreateService(MockSmtpServer.CreateUnreachableOptions());

            await Assert.ThrowsAsync<SmtpException>(() => service.SendMailAsync(new MailDto
            {
                ToEmailAddressList = ["mira@boilerplate.test"],
                Subject = "Lost",
                Message = "Lost"
            }));
        }

        private static MailService CreateService(SmtpOptions options)
        {
            return new MailService(Options.Create(options));
        }
    }
}
