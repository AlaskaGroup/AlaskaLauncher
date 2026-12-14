namespace AlaskaLauncher;

public partial class MainWindow
{
    Window ErrorWindow(Exception error)
    {
        var missing = error as MissingModFileException;
        string heading = missing == null ? T("Operation failed") : T("Missing mod file");
        var dialog = new Window
        {
            Owner = this, Title = "AlaskaLauncher   /   " + heading,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = Math.Min(520,SystemParameters.WorkArea.Width),
            SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false, Background = B("Ground"), Foreground = B("Ink"),
            Icon = Icon
        };
        var close = Btn(T("Close"), dialog.Close, missing == null);
        close.IsCancel = true;
        close.IsDefault = true;
        var buttons = Row();
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        var message = Stack();
        if (missing != null)
        {
            message.Children.Add(Txt(missing.Mod,18,"Ink",true));
            var path = Txt(missing.FileName,14,"Mint");
            path.FontFamily = new FontFamily("Consolas");
            message.Children.Add(path);
            message.Children.Add(Txt(T("Restore the missing file or reinstall the mod. You can also launch with all mods disabled."),14,"Soft"));
            buttons.Children.Add(Btn(T("Mod manager"),() =>
            {
                dialog.Close();
                modFilter = "local";
                modQuery = "";
                Go("Mods");
            },true));
        }
        else message.Children.Add(Txt(error.Message,14,"Soft"));
        buttons.Children.Add(close);
        var header = new DockPanel();
        header.Children.Add(Square(missing == null ? "file-lines" : "puzzle-piece"));
        header.Children.Add(TitleText(heading,30));
        var details = new ScrollViewer
        {
            Content = message, MaxHeight = Math.Min(245,SystemParameters.WorkArea.Height * .42),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        var body = Stack(header,Card(details),buttons);
        body.Margin = new(22,20,16,16);
        dialog.Content = new Border { Child = body, Background = B("Ground"), BorderBrush = Accent, BorderThickness = new(0,3,0,0) };
        return dialog;
    }
}
