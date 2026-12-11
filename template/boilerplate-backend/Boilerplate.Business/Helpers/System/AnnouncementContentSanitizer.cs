using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Ganss.Xss;

namespace Boilerplate.Business.Helpers.System
{
    public interface IAnnouncementContentSanitizer
    {
        SanitizedAnnouncementContent Sanitize(string html);

        string ToAbsoluteFileUrls(string html, string apiBaseUrl);
    }

    public sealed class SanitizedAnnouncementContent
    {
        public string Html { get; init; }
        public string Summary { get; init; }
        public IReadOnlyList<Guid> InlineFileRecordIdList { get; init; }
        public bool IsEmpty => string.IsNullOrWhiteSpace(Summary) && InlineFileRecordIdList.Count == 0;
    }

    [SingletonDependency]
    public partial class AnnouncementContentSanitizer : IAnnouncementContentSanitizer
    {
        public const int SummaryLength = 280;
        private const string Ellipsis = "…";
        private const string LinkRelation = "noopener noreferrer";
        private const string LinkTarget = "_blank";

        private static readonly HashSet<string> RemovedContentTags = new(["script", "style", "noscript", "template", "iframe", "object", "embed", "svg", "math", "textarea", "select", "title"], StringComparer.OrdinalIgnoreCase);

        private static readonly HtmlSanitizerOptions Options = new()
        {
            AllowedTags = new HashSet<string>(["p", "div", "br", "strong", "b", "em", "i", "u", "s", "del", "sub", "sup", "a", "h2", "h3", "ul", "ol", "li", "blockquote", "pre", "code", "img", "span"], StringComparer.OrdinalIgnoreCase),
            AllowedAttributes = new HashSet<string>(["href", "src", "alt"], StringComparer.OrdinalIgnoreCase),
            AllowedSchemes = new HashSet<string>(["http", "https", "mailto"], StringComparer.OrdinalIgnoreCase),
            UriAttributes = new HashSet<string>(["href", "src"], StringComparer.OrdinalIgnoreCase),
            AllowedCssProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            AllowedAtRules = new HashSet<AngleSharp.Css.Dom.CssRuleType>()
        };

        public SanitizedAnnouncementContent Sanitize(string html)
        {
            var inlineFileRecordIdList = new List<Guid>();
            var sanitizer = new HtmlSanitizer(Options) { KeepChildNodes = true };
            sanitizer.RemovingTag += (_, e) => ClearRemovedContent(e.Tag);
            sanitizer.PostProcessNode += (_, e) => PostProcess(e.Node, inlineFileRecordIdList);
            var sanitizedHtml = sanitizer.Sanitize(html ?? string.Empty).Trim();
            return new SanitizedAnnouncementContent
            {
                Html = sanitizedHtml,
                Summary = CreateSummary(sanitizedHtml),
                InlineFileRecordIdList = inlineFileRecordIdList.Distinct().ToList()
            };
        }

        public string ToAbsoluteFileUrls(string html, string apiBaseUrl)
        {
            return html.Replace("src=\"" + Urls.FileRecord, "src=\"" + apiBaseUrl.TrimEnd('/') + Urls.FileRecord, StringComparison.Ordinal);
        }

        private static void ClearRemovedContent(IElement element)
        {
            if (RemovedContentTags.Contains(element.LocalName))
            {
                element.InnerHtml = string.Empty;
            }
        }

        private static void PostProcess(INode node, List<Guid> inlineFileRecordIdList)
        {
            if (node is not IElement element)
            {
                return;
            }

            if (element.LocalName == "a")
            {
                element.SetAttribute("rel", LinkRelation);
                element.SetAttribute("target", LinkTarget);
                return;
            }

            if (element.LocalName != "img")
            {
                return;
            }

            var fileRecordId = GetFileRecordId(element.GetAttribute("src"));
            if (fileRecordId == null)
            {
                element.Remove();
                return;
            }

            element.SetAttribute("src", Urls.FileRecord + fileRecordId.Value.ToString("D"));
            inlineFileRecordIdList.Add(fileRecordId.Value);
        }

        private static Guid? GetFileRecordId(string source)
        {
            if (string.IsNullOrWhiteSpace(source) || !Uri.TryCreate(source, UriKind.RelativeOrAbsolute, out var uri))
            {
                return null;
            }

            var path = uri.IsAbsoluteUri ? uri.AbsolutePath : source.Split('?', '#')[0];
            var match = FileRecordPathRegex().Match(path);
            return match.Success && Guid.TryParse(match.Groups[1].Value, out var id) ? id : null;
        }

        private static string CreateSummary(string html)
        {
            var spacedHtml = BlockEndRegex().Replace(html, "$0 ");
            var text = WhitespaceRegex().Replace(new HtmlParser().ParseDocument(spacedHtml).Body?.TextContent ?? string.Empty, " ").Trim();
            return text.Length <= SummaryLength ? text : text[..(SummaryLength - Ellipsis.Length)].TrimEnd() + Ellipsis;
        }

        [GeneratedRegex(@"^/System/FileRecord/Get/([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})$")]
        private static partial Regex FileRecordPathRegex();

        [GeneratedRegex(@"<(br|/p|/div|/li|/h[1-6]|/blockquote|/pre)\b[^>]*>", RegexOptions.IgnoreCase)]
        private static partial Regex BlockEndRegex();

        [GeneratedRegex(@"\s+")]
        private static partial Regex WhitespaceRegex();
    }
}