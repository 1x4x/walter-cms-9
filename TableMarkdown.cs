using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Walter;

internal static class TableMarkdown
{
    internal const string Example = """
        | Product Name | Price | Stock Status | Category |
        |--------------|-------|--------------|----------|
        | Wireless Mouse | $29.99 | In Stock | Electronics |
        | Bluetooth Keyboard | $79.99 | Low Stock | Electronics |
        | USB-C Cable | $12.99 | Out of Stock | Accessories |
        | Laptop Stand | $45.00 | In Stock | Furniture |
        """;

    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .DisableHtml().UsePipeTables().Build();

    internal static string? Render(string source)
    {
        var doc = Markdown.Parse(source.Trim(), Pipeline);
        if (doc.Count != 1 || doc[0] is not Table table ||
            table.Count == 0 || table[0] is not TableRow { IsHeader: true })
            return null;

        foreach (var link in doc.Descendants<LinkInline>())
        {
            if (link.Url is null || !Uri.TryCreate(link.Url, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps)
                link.Url = "#";
        }
        return doc.ToHtml(Pipeline);
    }
}
