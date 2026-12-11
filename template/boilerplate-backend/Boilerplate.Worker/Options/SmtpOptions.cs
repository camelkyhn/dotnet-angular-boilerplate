namespace Boilerplate.Worker.Options
{
    public class SmtpOptions
    {
        public const string Smtp = "Smtp";

        public string Host { get; set; }
        public int Port { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string FromAddress { get; set; }
        public bool EnableSsl { get; set; }
    }
}
