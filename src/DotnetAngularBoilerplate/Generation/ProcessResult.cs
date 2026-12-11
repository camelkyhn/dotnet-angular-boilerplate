namespace DotnetAngularBoilerplate.Generation
{
    public sealed record ProcessResult(int ExitCode, string Output)
    {
        public bool IsSuccessful => ExitCode == 0;
    }
}