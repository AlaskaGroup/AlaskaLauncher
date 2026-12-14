using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using System.Windows.Documents;
using Inline = Markdig.Syntax.Inlines.Inline;

namespace AlaskaLauncher;

public partial class MainWindow
{
    StackPanel Notes(string markdown)
    {
        var body = Stack();
        body.Visibility = Visibility.Collapsed;
        var toggle = ActionLink("⌄   " + T("Release notes"), () => { });
        toggle.HorizontalAlignment = HorizontalAlignment.Left;
        toggle.Click += (_, _) =>
        {
            if (body.Children.Count == 0)
                foreach (var block in Markdown.Parse(markdown, new MarkdownPipelineBuilder().UseAutoLinks().DisableHtml().Build()))
                    body.Children.Add(RenderBlock(block));
            bool show = body.Visibility == Visibility.Collapsed;
            body.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            toggle.Content = (show ? "⌃   " : "⌄   ") + T("Release notes");
        };
        return Stack(toggle, body);
    }

    UIElement RenderBlock(Markdig.Syntax.Block block)
    {
        if (block is ThematicBreakBlock) return new Border { Height = 1, Margin = new(0,10,0,10), Background = B("Edge") };
        if (block is CodeBlock code)
        {
            var pre = Txt(code.Lines.ToString(), 13);
            pre.FontFamily = new("Consolas");
            return new Border { Child = pre, Background = B("Ground"), Padding = new(10), CornerRadius = new(6) };
        }
        if (block is ContainerBlock group)
        {
            var rows = Stack();
            var list = group as ListBlock;
            int.TryParse(list?.OrderedStart, out int index);
            foreach (var child in group)
            {
                var rendered = RenderBlock(child);
                if (list == null) rows.Children.Add(rendered);
                else
                {
                    var prefix = Txt(list.IsOrdered ? $"{index++}." : "•", 15, "Mint", true);
                    prefix.MinWidth = 14; prefix.VerticalAlignment = VerticalAlignment.Top;
                    var row = new DockPanel();
                    row.Children.Add(prefix); row.Children.Add(rendered);
                    rows.Children.Add(row);
                }
            }
            return group is QuoteBlock ? new Border { BorderBrush = B("Mint"), BorderThickness = new(3,0,0,0),
                Child = rows, Margin = new(0,7,0,7), Padding = new(14,3,7,3), Background = Tile } : rows;
        }
        var text = Txt("");
        if (block is HeadingBlock h)
        {
            text.FontSize = Math.Max(17, 26 - h.Level * 2);
            text.FontWeight = FontWeights.Bold; text.Margin = new(0,15,0,5);
        }
        else text.LineHeight = 21;
        if (block is LeafBlock { Inline: { } inline }) WriteInlines(inline, text.Inlines);
        return text;
    }

    void WriteInlines(ContainerInline source, InlineCollection output)
    {
        foreach (Inline item in source)
        {
            switch (item)
            {
                case LiteralInline literal: output.Add(literal.Content.ToString()); break;
                case LineBreakInline br:
                    if (br.IsHard) output.Add(new LineBreak()); else output.Add(" ");
                    break;
                case CodeInline code:
                    output.Add(new Run(code.Content) { FontFamily = new("Consolas"), Foreground = B("Hover"), Background = B("Lift") });
                    break;
                case AutolinkInline auto:
                    var url = LinkSpan(auto.Url); url.Inlines.Add(auto.Url); output.Add(url); break;
                case ContainerInline nested:
                    Span span = item switch
                    {
                        EmphasisInline { DelimiterCount: 2 } => new Bold(),
                        EmphasisInline => new Italic(),
                        LinkInline { IsImage: false } link => LinkSpan(link.Url),
                        _ => new Span()
                    };
                    WriteInlines(nested, span.Inlines); output.Add(span);
                    break;
            }
        }
    }

    Span LinkSpan(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.Host == "" || uri.UserInfo != "")
            return new Span();
        var link = new Hyperlink { Foreground = B("Mint"), ToolTip = uri.AbsoluteUri };
        link.Click += (_, _) => { try { Open(uri.AbsoluteUri); } catch (Exception ex) { Error(ex); } };
        return link;
    }
}
