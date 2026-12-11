namespace DotnetAngularBoilerplate.Scaffolding
{
    public sealed record LocalizationText(string FileName, string Key)
    {
        public const string SourceFileName = "en.json";

        public bool NeedsTranslation => FileName != SourceFileName;
    }
}