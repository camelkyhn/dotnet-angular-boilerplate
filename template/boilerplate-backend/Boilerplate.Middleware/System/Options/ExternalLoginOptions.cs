namespace Boilerplate.Middleware.System.Options
{
    public class ExternalLoginOptions
    {
        public const string ExternalLogin = "ExternalLogin";

        public ExternalLoginProviderOptions Google { get; set; } = new();

        public ExternalLoginProviderOptions Microsoft { get; set; } = new();
    }

    public class ExternalLoginProviderOptions
    {
        public bool IsEnabled { get; set; }

        public string ClientId { get; set; }

        public string ClientSecret { get; set; }
    }
}