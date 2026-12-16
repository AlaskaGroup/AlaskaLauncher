namespace AlaskaLauncher;

public partial class MainWindow
{
    bool Ask(string text, string? heading = null)
    {
        if (!Dispatcher.CheckAccess()) return Dispatcher.Invoke(() => Ask(text, heading));
        Window? dialog = null;
        var no = Btn(T("No"), () => { if (dialog != null) dialog.DialogResult = false; });
        var yes = Btn(T("Yes"), () => { if (dialog != null) dialog.DialogResult = true; }, true);
        no.IsDefault = true;
        no.IsCancel = true;
        no.MinWidth = yes.MinWidth = 100;
        var actions = Row(no, yes);
        actions.HorizontalAlignment = HorizontalAlignment.Right;
        actions.Margin = new(0, 10, 0, 0);
        dialog = DialogWindow(heading ?? T("Confirm"), text, "comment-dots", actions);
        dialog.Loaded += (_, _) => no.Focus();
        return dialog.ShowDialog() == true;
    }

    void Inform(string heading, string message)
    {
        if (!Dispatcher.CheckAccess()) { Dispatcher.Invoke(() => Inform(heading, message)); return; }
        Window? dialog = null;
        var close = Btn(T("Close"), () => dialog?.Close(), true);
        close.MinWidth = 100;
        close.IsDefault = true;
        close.IsCancel = true;
        var actions = Row(close);
        actions.HorizontalAlignment = HorizontalAlignment.Right;
        actions.Margin = new(0, 10, 0, 0);
        dialog = DialogWindow(heading, message, "file-lines", actions);
        dialog.Loaded += (_, _) => close.Focus();
        dialog.ShowDialog();
    }

    Window DialogWindow(string heading, string message, string icon, UIElement actions)
    {
        var dialog = new Window
        {
            Owner = this, Title = "AlaskaLauncher   /   " + heading,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = Math.Min(520, SystemParameters.WorkArea.Width),
            SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.None, ShowInTaskbar = false,
            Background = B("Ground"), Foreground = B("Ink"), Icon = Icon
        };
        var header = new DockPanel();
        header.Children.Add(Square(icon));
        header.Children.Add(TitleText(heading, 26));
        var messagePanel = Stack();
        foreach (var raw in (message ?? "").Replace("\r\n", "\n").Split('\n'))
        {
            var line = raw.TrimEnd();
            if (line.Length == 0)
            {
                messagePanel.Children.Add(new Border { Height = 7 });
                continue;
            }
            var text = Txt(line, 14, "Ink");
            text.Margin = new(0, 2, 0, 2);
            if (LooksLikePath(line))
            {
                text.FontFamily = new FontFamily("Consolas");
                text.FontSize = 12;
                text.Foreground = B("Soft");
            }
            messagePanel.Children.Add(text);
        }
        var scroll = new ScrollViewer
        {
            Content = messagePanel, MaxHeight = Math.Min(360, SystemParameters.WorkArea.Height * .55),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        dialog.Content = new Border
        {
            Child = Stack(header, scroll, actions), Background = B("Ground"), BorderBrush = Accent,
            BorderThickness = new(0, 3, 0, 0), Padding = new(22, 18, 22, 16)
        };
        return dialog;
    }

    static bool LooksLikePath(string line)
    {
        var text = line.Trim();
        return text.StartsWith(@"\\", StringComparison.Ordinal) ||
            text.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            (text.Length > 2 && char.IsLetter(text[0]) && text[1] == ':' && (text[2] == '\\' || text[2] == '/'));
    }
}
