namespace Boilerplate.Middleware.Dtos.System.FileRecords
{
    public class FileContentDto
    {
        public string Name { get; set; }

        public string ContentType { get; set; }

        public byte[] Content { get; set; }
    }
}