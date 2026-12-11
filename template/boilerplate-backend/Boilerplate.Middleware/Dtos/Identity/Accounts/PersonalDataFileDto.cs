namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class PersonalDataFileDto
    {
        public byte[] Content { get; set; }
        public string ContentType { get; set; }
        public string FileName { get; set; }
    }
}