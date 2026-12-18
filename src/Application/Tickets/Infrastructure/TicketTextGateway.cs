using Deskizr.Application.Tickets.Domain;
using Markdig;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>
/// Markdown rendered with Markdig, configured to the original's MarkdownSharp options (<c>StringExtensions.HtmlFromMarkdown</c>:
/// automatic links, e-mail links and a line break for each new line; DEV-11), and every HTML sanitized with HtmlSanitizer's defaults, as
/// the original's <c>new HtmlSanitizer().Sanitize</c>.
/// </summary>
public sealed class TicketTextGateway : ITicketTextGateway
{
    private static readonly MarkdownPipeline s_pipeline = new MarkdownPipelineBuilder()
        .UseAutoLinks()
        .UseSoftlineBreakAsHardlineBreak()
        .Build();

    private readonly Ganss.Xss.HtmlSanitizer _sanitizer = new();

    public string ToSafeHtml(string? text, bool isHtml)
    {
        var content = text ?? string.Empty;
        return _sanitizer.Sanitize(isHtml ? content : Markdown.ToHtml(content, s_pipeline));
    }
}
