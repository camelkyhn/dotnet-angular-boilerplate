using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Worker.Options;

namespace Boilerplate.Tests.Mocks.Components
{
    public sealed class MockSmtpServer : IDisposable
    {
        public const string Sender = "noreply@boilerplate.test";

        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _cancellation = new();
        private readonly Task _acceptTask;

        public ConcurrentQueue<MockSmtpMessage> Messages { get; } = new();

        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        public MockSmtpServer()
        {
            _listener.Start();
            _acceptTask = AcceptAsync(_cancellation.Token);
        }

        public SmtpOptions CreateOptions() => new() { Host = IPAddress.Loopback.ToString(), Port = Port, Username = Sender, Password = "password", EnableSsl = false };

        public static SmtpOptions CreateUnreachableOptions()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return new SmtpOptions { Host = IPAddress.Loopback.ToString(), Port = port, Username = Sender, Password = "password", EnableSsl = false };
        }

        public void Dispose()
        {
            _cancellation.Cancel();
            _listener.Stop();
            try
            {
                _acceptTask.Wait(TimeSpan.FromSeconds(5));
            }
            catch (AggregateException)
            {
            }

            _cancellation.Dispose();
        }

        private async Task AcceptAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                using var client = await _listener.AcceptTcpClientAsync(cancellationToken);
                await HandleAsync(client, cancellationToken);
            }
        }

        private async Task HandleAsync(TcpClient client, CancellationToken cancellationToken)
        {
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII);
            await using var writer = new StreamWriter(stream, Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };
            var message = new MockSmtpMessage();
            await writer.WriteLineAsync("220 boilerplate.test ESMTP");
            while (!cancellationToken.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(cancellationToken);
                if (line == null)
                {
                    return;
                }

                var command = line.ToUpperInvariant();
                if (command.StartsWith("EHLO", StringComparison.Ordinal) || command.StartsWith("HELO", StringComparison.Ordinal))
                {
                    await writer.WriteLineAsync("250 boilerplate.test");
                }
                else if (command.StartsWith("MAIL FROM:", StringComparison.Ordinal))
                {
                    message.From = line["MAIL FROM:".Length..].Trim('<', '>', ' ');
                    await writer.WriteLineAsync("250 OK");
                }
                else if (command.StartsWith("RCPT TO:", StringComparison.Ordinal))
                {
                    message.Recipients.Add(line["RCPT TO:".Length..].Trim('<', '>', ' '));
                    await writer.WriteLineAsync("250 OK");
                }
                else if (command == "DATA")
                {
                    await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
                    var data = new StringBuilder();
                    while (true)
                    {
                        var dataLine = await reader.ReadLineAsync(cancellationToken);
                        if (dataLine == null || dataLine == ".")
                        {
                            break;
                        }

                        data.AppendLine(dataLine);
                    }

                    message.Data = data.ToString();
                    Messages.Enqueue(message);
                    message = new MockSmtpMessage();
                    await writer.WriteLineAsync("250 OK");
                }
                else if (command == "QUIT")
                {
                    await writer.WriteLineAsync("221 Bye");
                    return;
                }
                else
                {
                    await writer.WriteLineAsync("250 OK");
                }
            }
        }
    }

    public sealed class MockSmtpMessage
    {
        public string From { get; set; }
        public List<string> Recipients { get; } = [];
        public string Data { get; set; }
    }
}
