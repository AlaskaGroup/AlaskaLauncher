namespace AlaskaLauncher;

public partial class MainWindow
{
    Window InstallPrompt(string version, string variant, Asset package, string folder, bool update)
    {
        var vodka = variant == "Vodka";
        var victory = variant == "Victory";
        var heading = vodka ? T(update ? "Update Vodka" : "Install Vodka")
            : victory ? T(update ? "Update VIctory Bogdy" : "Install VIctory Bogdy")
            : T(update ? "Update LarpCity" : "Install LarpCity");
        var source = vodka ? "GitHub / skuza-oss/vodka"
            : victory ? "GitHub / ByBogdy/victory-bogdy"
            : package.LocalFile!=null ? T("Local") :
            package.Pinned ? "LarpCity   /   SHA-256" : "LarpCity";
        var dialog = new Window
        {
            Owner = this, Title = "AlaskaLauncher • " + heading, Icon = Icon,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false, SizeToContent = SizeToContent.Height,
            Width = Math.Min(520, SystemParameters.WorkArea.Width),
            Background = B("Ground"), Foreground = B("Ink")
        };
        var header = new DockPanel { Margin = new(0, 0, 0, 10) };
        header.Children.Add(Square("download"));
        header.Children.Add(TitleText(heading, 26));
        var path = Txt(folder, 14);
        path.FontFamily = new FontFamily("Consolas");
        path.TextWrapping = TextWrapping.Wrap;
        var destination = Label(T("Installation folder"));
        destination.Margin = new(0, 16, 0, 4);
        var details = Card(Label($"Windows · {variant}   /   {version}"),
            Txt(package.name, 16, "Ink", true),
            Txt($"{package.size / 1048576d:N1} MB    ·    {source}", 14, "Soft"),
            destination, path);
        if (vodka)
        {
            var detailList = (StackPanel)details.Child;
            detailList.Children.Add(Label(T("Vodka requirements")));
            detailList.Children.Add(Txt(T("Vodka requires the Direct3D 12 Agility SDK. The required and recommended runtimes are installed with it:"), 13, "Soft"));
            foreach (var component in VodkaRuntimes.Components)
            {
                var line = Txt("•   " + component.Label + "   ·   " + T(component.Required ? "Required" : "Recommended"), 13, "Soft");
                line.Margin = new(0, 1, 0, 1);
                detailList.Children.Add(line);
            }
        }
        var cancel = Btn(T("Cancel"), () => dialog.DialogResult = false);
        cancel.IsCancel = true;
        dialog.Loaded += (_, _) => cancel.Focus();
        var confirm = Btn(T(update ? "Update" : "Install"), () => dialog.DialogResult = true, true);
        cancel.MinWidth = confirm.MinWidth = 100;
        var actions = Row(cancel, confirm);
        actions.HorizontalAlignment = HorizontalAlignment.Right;
        actions.Margin = new(0, 10, 0, 0);
        var body = Stack(header, new ScrollViewer
        {
            Content = details, MaxHeight = SystemParameters.WorkArea.Height * .55,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        }, actions);
        dialog.Content = new Border
        {
            Child = body, Background = B("Ground"), Padding = new(22, 18, 22, 16),
            BorderThickness = new(1), BorderBrush = B("Edge")
        };
        return dialog;
    }
}
