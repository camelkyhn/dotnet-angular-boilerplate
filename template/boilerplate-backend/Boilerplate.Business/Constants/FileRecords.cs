namespace Boilerplate.Business.Constants
{
    public static class FileRecords
    {
        public const long MaximumImageLength = 5 * 1024 * 1024;
#if ANNOUNCEMENTS
        public const long MaximumAnnouncementFileLength = 10 * 1024 * 1024;
#endif
        public const string PdfContentType = "application/pdf";
        public const string PdfExtension = ".pdf";
    }
}