using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Documents;

namespace AlaskaLauncher;

public partial class MainWindow
{
    internal enum ConsoleLevel { Info, Start, Warn, Error }
    sealed record ConsoleEntry(DateTime At, ConsoleLevel Level, string Text);
    const int ConsoleHistoryLimit = 2000;
    const int ConsoleVisibleLimit = 300;
    readonly List<ConsoleEntry> consoleEntries = [];
    StackPanel? consoleLines;
    ScrollViewer? consoleScroll;

    void Log(string text, ConsoleLevel level = ConsoleLevel.Info)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        if (!Dispatcher.CheckAccess())
        {
            if (!Dispatcher.HasShutdownStarted) Dispatcher.BeginInvoke(() => Log(text, level));
            return;
        }
        var entry = new ConsoleEntry(DateTime.Now, level, text.TrimEnd());
        consoleEntries.Add(entry);
        if (consoleEntries.Count > ConsoleHistoryLimit)
            consoleEntries.RemoveRange(0, consoleEntries.Count - ConsoleHistoryLimit);
        if (consoleLines is not { } lines) return;
        if (lines.Children.Count > 0 && lines.Children[0] is FrameworkElement { Tag: "empty" })
            lines.Children.RemoveAt(0);
        lines.Children.Add(ConsoleLine(entry));
        while (lines.Children.Count > ConsoleVisibleLimit) lines.Children.RemoveAt(0);
        consoleScroll?.ScrollToEnd();
    }

    string ConsoleText() => string.Join(Environment.NewLine,
        consoleEntries.Select(entry => entry.At.ToString("HH:mm:ss") + "   " + entry.Text));

    void CopyConsole()
    {
        if (consoleEntries.Count == 0)
        {
            Notice(T("No output yet."));
            return;
        }
        try
        {
            Clipboard.SetText(ConsoleText());
            Notice(T("Log copied to clipboard."));
        }
        catch (Exception ex) when (ex is ExternalException or ThreadStateException) { Notice(ex.Message); }
    }

    TextBlock ConsoleLine(ConsoleEntry entry)
    {
        var line = new TextBlock
        {
            FontFamily = new FontFamily("Consolas"), FontSize = 12, TextWrapping = TextWrapping.Wrap,
            Margin = new(0, 1, 0, 1)
        };
        line.Inlines.Add(new Run(entry.At.ToString("HH:mm:ss") + "   ") { Foreground = B("Mute") });
        line.Inlines.Add(new Run(entry.Text)
        {
            Foreground = entry.Level switch
            {
                ConsoleLevel.Error => B("Error"),
                ConsoleLevel.Warn => B("Warn"),
                ConsoleLevel.Start => B("Good"),
                _ => B("Mute")
            }
        });
        return line;
    }

    void ConsoleSection()
    {
        var lines = new StackPanel();
        if (consoleEntries.Count == 0)
        {
            var empty = Txt(T("No output yet."), 12, "Mute");
            empty.FontFamily = new FontFamily("Consolas");
            empty.Margin = new(0, 2, 0, 2);
            empty.Tag = "empty";
            lines.Children.Add(empty);
        }
        else
        {
            foreach (var entry in consoleEntries.Skip(Math.Max(0, consoleEntries.Count - ConsoleVisibleLimit)))
                lines.Children.Add(ConsoleLine(entry));
        }
        var scroll = new ScrollViewer
        {
            Content = lines, MinHeight = 70, MaxHeight = 220, Margin = new(0, 8, 0, 0),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        var title = Label(T("Output console"));
        title.VerticalAlignment = VerticalAlignment.Center;
        var copy = Btn(T("Copy"), CopyConsole);
        copy.FontSize = 12;
        copy.Padding = new(10, 3, 10, 3);
        copy.MinHeight = 26;
        copy.VerticalAlignment = VerticalAlignment.Center;
        copy.Margin = new(0, 0, 0, 0);
        Add(new Border
        {
            Background = ColorBrush("#0B1018"), BorderBrush = B("Edge"), BorderThickness = new(1),
            CornerRadius = new(10), Padding = new(14, 9, 14, 11), Margin = new(26, 26, 26, 26),
            Child = Stack(Split(title, copy), scroll)
        });
        consoleLines = lines;
        consoleScroll = scroll;
        Dispatcher.BeginInvoke(() => scroll.ScrollToEnd(), System.Windows.Threading.DispatcherPriority.Loaded);
    }

    static string StripConsoleCodes(string line) =>
        Regex.Replace(line, "\u001b\\[[0-9;?]*[ -/]*[@-~]", "");

    static ConsoleLevel ClassifyOutput(string line)
    {
        var text = line.TrimStart();
        var match = Regex.Match(text,
            @"^(?:(?:\d{4}-\d\d-\d\d[T ]\S+)\s+)?\[?(?<level>TRACE|DEBUG|INFO|WARN|WARNING|ERROR|FATAL|PANIC|CRITICAL)\]?(?=$|[\s:])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (match.Success)
        {
            var level = match.Groups["level"].Value.ToUpperInvariant();
            return level switch
            {
                "ERROR" or "FATAL" or "PANIC" or "CRITICAL" => ConsoleLevel.Error,
                "WARN" or "WARNING" => ConsoleLevel.Warn,
                _ => ConsoleLevel.Info
            };
        }
        if (Regex.IsMatch(text, @"^(error|fatal|panic|exception|failed|failure|crash)\b|^unhandled exception\b|^thread .* panicked\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return ConsoleLevel.Error;
        if (Regex.IsMatch(text, @"^(warn|warning)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return ConsoleLevel.Warn;
        if (Regex.IsMatch(text, @"^(starting|started)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return ConsoleLevel.Start;
        return ConsoleLevel.Info;
    }

    async Task PumpOutputAsync(StreamReader reader)
    {
        try
        {
            while (await reader.ReadLineAsync() is { } raw)
            {
                var line = StripConsoleCodes(raw).Trim();
                if (line.Length == 0) continue;
                Log(line, ClassifyOutput(line));
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException) { }
    }
}
