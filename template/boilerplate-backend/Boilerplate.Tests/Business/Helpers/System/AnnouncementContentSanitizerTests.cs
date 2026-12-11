using System;
using System.Linq;
using Boilerplate.Business.Helpers.System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Business.Helpers.System
{
    [TestClass]
    public sealed class AnnouncementContentSanitizerTests
    {
        private static readonly Guid FileRecordId = Guid.Parse("4f6a2b1c-8d3e-4a5b-9c7d-0e1f2a3b4c5d");
        private static readonly string FileRecordUrl = "/System/FileRecord/Get/" + FileRecordId.ToString("D");

        private readonly AnnouncementContentSanitizer _sanitizer = new();

        [TestMethod]
        public void SanitizeKeepsTheAllowedFormatting()
        {
            const string html = "<h2>Title</h2><div><strong>Bold</strong> <em>italic</em> <u>under</u> <del>strike</del> <s>old</s><br><br>Next</div><ul><li>Item<ul><li>Nested</li></ul></li></ul><blockquote>Quote</blockquote><pre>Code</pre>";

            var result = _sanitizer.Sanitize(html);

            Assert.AreEqual(html, result.Html);
        }

        [TestMethod]
        public void SanitizeRemovesScriptsEventHandlersStylesAndClasses()
        {
            var result = _sanitizer.Sanitize("<p onclick=\"alert(1)\" style=\"color:red\" class=\"danger\">Text</p><script>alert(1)</script><style>p { color: red; }</style><iframe src=\"https://example.com\">Frame</iframe>");

            Assert.AreEqual("<p>Text</p>", result.Html);
        }

        [TestMethod]
        public void SanitizeKeepsTheTextOfTagsThatAreNotAllowed()
        {
            var result = _sanitizer.Sanitize("<section><h1>Heading</h1><table><tr><td>Cell</td></tr></table></section>");

            Assert.AreEqual("HeadingCell", result.Html);
        }

        [TestMethod]
        public void SanitizeKeepsTheTextAndImagesOfTheEditorAndRemovesItsMarkup()
        {
            var html = $"<!--block--><div>Line<br><br>Next</div><!--block--><div><figure data-trix-attachment=\"{{&quot;url&quot;:&quot;{FileRecordUrl}&quot;}}\" data-trix-content-type=\"image\" class=\"attachment attachment--preview\"><img src=\"{FileRecordUrl}\" width=\"640\" height=\"480\"><figcaption class=\"attachment__caption\"></figcaption></figure></div>";

            var result = _sanitizer.Sanitize(html);

            Assert.AreEqual($"<div>Line<br><br>Next</div><div><img src=\"{FileRecordUrl}\"></div>", result.Html);
            Assert.AreEqual("Line Next", result.Summary);
            CollectionAssert.AreEqual(new[] { FileRecordId }, result.InlineFileRecordIdList.ToArray());
        }

        [TestMethod]
        public void SanitizeOpensLinksInANewTabWithoutTheOpener()
        {
            var result = _sanitizer.Sanitize("<p><a href=\"https://example.com/page\" target=\"_self\" rel=\"opener\">Link</a></p>");

            Assert.AreEqual("<p><a href=\"https://example.com/page\" rel=\"noopener noreferrer\" target=\"_blank\">Link</a></p>", result.Html);
        }

        [TestMethod]
        [DataRow("javascript:alert(1)")]
        [DataRow("data:text/html;base64,PHNjcmlwdD4=")]
        [DataRow("vbscript:msgbox(1)")]
        public void SanitizeRemovesLinksWithAnUnsafeScheme(string href)
        {
            var result = _sanitizer.Sanitize($"<p><a href=\"{href}\">Link</a></p>");

            Assert.DoesNotContain(href, result.Html);
            Assert.DoesNotContain("href", result.Html);
        }

        [TestMethod]
        [DataRow("/System/FileRecord/Get/{0}")]
        [DataRow("https://api.example.com/System/FileRecord/Get/{0}")]
        [DataRow("https://api.example.com/System/FileRecord/Get/{0}?v=2")]
        public void SanitizeKeepsTheImagesOfFileRecordsAsRelativeUrlsAndCollectsTheirIds(string source)
        {
            var result = _sanitizer.Sanitize($"<p><img src=\"{source.Replace("{0}", FileRecordId.ToString("D").ToUpperInvariant(), StringComparison.Ordinal)}\" alt=\"Chart\"><img src=\"{FileRecordUrl}\"></p>");

            Assert.AreEqual($"<p><img src=\"{FileRecordUrl}\" alt=\"Chart\"><img src=\"{FileRecordUrl}\"></p>", result.Html);
            CollectionAssert.AreEqual(new[] { FileRecordId }, result.InlineFileRecordIdList.ToArray());
        }

        [TestMethod]
        [DataRow("https://example.com/image.png")]
        [DataRow("/System/FileRecord/Get/not-a-guid")]
        [DataRow("/System/FileRecord/Delete/4f6a2b1c-8d3e-4a5b-9c7d-0e1f2a3b4c5d")]
        [DataRow("data:image/png;base64,iVBORw0KGgo=")]
        [DataRow("")]
        public void SanitizeRemovesImagesThatAreNotFileRecords(string source)
        {
            var result = _sanitizer.Sanitize($"<p>Text<img src=\"{source}\"></p>");

            Assert.AreEqual("<p>Text</p>", result.Html);
            Assert.IsEmpty(result.InlineFileRecordIdList);
        }

        [TestMethod]
        public void SanitizeSummarizesTheTextWithSpacesBetweenBlocks()
        {
            var result = _sanitizer.Sanitize("<h2>Planned</h2><p>Line one<br>line   two</p><ul><li>First</li><li>Second</li></ul>");

            Assert.AreEqual("Planned Line one line two First Second", result.Summary);
        }

        [TestMethod]
        public void SanitizeShortensALongSummaryWithAnEllipsis()
        {
            var result = _sanitizer.Sanitize("<p>" + string.Join(' ', Enumerable.Repeat("word", 100)) + "</p>");

            Assert.AreEqual(AnnouncementContentSanitizer.SummaryLength, result.Summary.Length);
            Assert.EndsWith("word…", result.Summary);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("<p> </p><p><br></p>")]
        [DataRow("<script>alert(1)</script>")]
        public void SanitizeReportsContentWithoutTextOrImagesAsEmpty(string html)
        {
            Assert.IsTrue(_sanitizer.Sanitize(html).IsEmpty);
        }

        [TestMethod]
        public void SanitizeDoesNotReportContentWithOnlyAnImageAsEmpty()
        {
            var result = _sanitizer.Sanitize($"<p><img src=\"{FileRecordUrl}\"></p>");

            Assert.IsFalse(result.IsEmpty);
            Assert.AreEqual(string.Empty, result.Summary);
        }

        [TestMethod]
        public void ToAbsoluteFileUrlsPrefixesOnlyTheImagesOfFileRecords()
        {
            var html = $"<p><img src=\"{FileRecordUrl}\"><a href=\"{FileRecordUrl}\">File</a></p>";

            var result = _sanitizer.ToAbsoluteFileUrls(html, "https://api.example.com/");

            Assert.AreEqual($"<p><img src=\"https://api.example.com{FileRecordUrl}\"><a href=\"{FileRecordUrl}\">File</a></p>", result);
        }
    }
}