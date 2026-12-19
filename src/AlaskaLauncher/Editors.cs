using System.Windows.Input;
using System.Globalization;
namespace AlaskaLauncher;

public partial class MainWindow
{
    static List<CnfIni.Row> Read(string path) => File.Exists(path) ? CnfIni.Rows(File.ReadAllText(path)).ToList() : [];
    void Snapshot(string file)
    {
        Edit();
        RunnerPackage.RequireRealFolder(Path.GetDirectoryName(file)!);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        if (File.Exists(file))
        {
            var dir = Directory.CreateDirectory(Path.Combine(Root, "backups", "configurations")).FullName;
            File.Copy(file, Path.Combine(dir, $"{DateTime.UtcNow.Ticks}-{Path.GetFileName(file)}"));
        }
    }
    bool NeedPort(string port)
    {
        if (PortInstalled(port)) return false;
        Add(Card(Txt(T("Install or locate this port to edit its files.")),
            Btn(T("Launch"), () => Go("Launch")))); return true;
    }
    void AddGameTabs(bool controls)
    {
        var tabs = Row(Pill(T("Settings"), () => Go("Game"), !controls),
            Pill(T("Controls"), () => Go("Keys"), controls));
        tabs.Margin = new(0,0,0,8);
        Add(tabs);
    }
    string section = "Display";
    string ControlsFile => new[] { Runner, Data, Path.Combine(Runner, "bin") }.Select(x => Path.Combine(x, "controls.ini")).FirstOrDefault(File.Exists) ?? Path.Combine(Runner, "controls.ini");
    // Group related LarpCity F10 keys across files, preserving unknown keys in Advanced.
    static string Category(string key) => key switch
    {
        "monitor" or "console" or "display_mode" or "resolution" or "stretch" or "gamma" or "exposure" or "sync_interval" or "hdr" or
            "hdr_peak_brightness" or "hdr_black_level" or "hdr_brightness" or "hdr_paper_white" => "Display",
        "upscaler" or "scaling_mode" or "upscaler_mode" or "upscaler_sharpening" or "upscaler_sharpener" or "taa" or "texture_detail" or "motion_blur" or
            "motion_blur_limit" or "motion_blur_scale" or "ray_reconstruction" or "neural_rendering" or "neural_rendering_scale" or "depth_of_field" or
            "vignette" or "aim_vignette" or "dark_edges" or "heat_haze" or "draw_scale" or "crowd_density" or "traffic_density" or "rain_fix" => "Quality",
        "frame_rate" or "stream_budget" or "card_budget" or "shader_heap" or "frame_generation" or "frame_generator" or "perf_overlay" or
            "frame_warp" or "frame_warp_reach" or "perf_alerts" => "Performance",
        "first_person" or "first_person_fov" or "controls" or "prompts" or "ds_triggers" or "ds_trigger_strength" or "ds_lightbar" or "ds_haptics" or "haptics_gain" => "Controls",
        "enabled" or "sensitivity" or "mouse_sensitivity" or "ads_sensitivity" or "invert_y" or "wheel_invert" or "lmb_melee" or "stick_drag_range" or "walk_scale" or "vehicle_auto_center" or "keyboard_driving" or "flight_mouse" => "Keys & mouse",
        "language" or "style" or "see" or "text" or "advisor" or "panel_corner" or "panel_scale" or "panel_opacity" or "panel_color" or "panel_small_detail" => "Game",
        "reflex" or "fg_backend" or "mfg_unlocker" or "nvapi_cvv" => "Driver",
        _ => "Advanced"
    };
    string query = "";
    void SettingsPage()
    {
        var port = selectedPort;
        var larp = port == "LarpCity";
        AddGameTabs(false);
        var settings = PortSettingsPath(port);
        var config = Read(settings);
        var search = SearchBox(144); search.Text = query;
        var nav = Stack(WithHint(search));
        foreach (var category in new[] { "Display", "Quality", "Performance", "Controls", "Game", "Driver", "Advanced", "Keys & mouse" })
        {
            var button = Btn(T(category), () => { section = category; query = ""; Go(page); });
            button.HorizontalContentAlignment = HorizontalAlignment.Left;
            button.Margin = new(0,2,0,1); button.Padding = new(12,7,5,7);
            button.Background = category == section && query == "" ? B("Primary") : Brushes.Transparent;
            nav.Children.Add(button);
        }
        var side = Card(nav); side.Padding = new(12); side.Margin = new(0);
        var help = Card(Label(T("Applies on the next play")), Txt(T("Changes are saved to the selected runner. Press F10 in the game to open its menu. Hover over a setting to see its file and key."),16),
            Txt(larp ? "LarpCity  /  F10" : PortTitle(port)+"  /  settings.ini", 13,"Soft"));
        help.Margin = new(0); help.Padding = new(16);
        if (!PortInstalled(port)) ((StackPanel)help.Child).Children.Add(Stack(Txt(T("Install or locate this port to edit its files."),14,"Warn"), Btn(T("Launch"), () => Go("Launch"), true)));
        var content = Stack();
        var center = Card(); center.Margin = new(14,0,14,0); center.Padding = new(18,12,18,8);
        var body = new DockPanel();
        center.Child = body;
        Grid layout = new();
        foreach (var size in new[] { new GridLength(176), new GridLength(1,GridUnitType.Star), new GridLength(210) })
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = size });
        Grid.SetColumn(center,1); Grid.SetColumn(help,2);
        layout.Children.Add(side); layout.Children.Add(center); layout.Children.Add(help);
        layout.SetBinding(HeightProperty, new System.Windows.Data.Binding("ViewportHeight") { Source = Viewport });
        Add(layout);

        (CnfIni.Row row, string value)[] Preset(string mode) =>
            config.Where(x => x.Key is "upscaler_mode" or "motion_blur" or "texture_detail")
                .Select(x => (row: x, value: mode == "default" ? "default" : x.Key switch
                {
                    "upscaler_mode" => mode, "motion_blur" => "off",
                    _ => mode == "performance" ? "1 level down" : "full"
                })).Where(x => Definition(x.row)?.Values.Any(v => v.Value == x.value) == true).ToArray();
        void Apply(string mode)
        {
            RequirePort(port);
            var edits = Preset(mode);
            if (edits.Length == 0) throw new IOException(T("No supported settings yet. Run the game first."));
            if (!Ask(string.Join("\n", edits.Select(x => x.row.Key + " = " + x.value)))) return;
            Snapshot(settings);
            foreach (var (row, v) in edits) CnfIni.Save(settings, row.Section, row.Key, v, row.Value);
            Go(page);
        }
        var reset = ActionLink(T("Reset preset"), () => Apply("default"));
        reset.HorizontalAlignment = HorizontalAlignment.Left; reset.IsEnabled = config.Count > 0;
        DockPanel.SetDock(reset,Dock.Bottom); body.Children.Add(reset);
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = content };
        body.Children.Add(scroll);
        var presets = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = new(-5,12,-5,2) };
        foreach (var (mode, caption) in new[] { ("quality", T("Full textures")), ("balanced", T("Balanced rendering")), ("performance", T("Lower texture detail")) })
        {
            var edits = Preset(mode);
            bool active = edits.Any(e => e.row.Key == "upscaler_mode") && edits.All(e => e.value == e.row.Value);
            var btn = Btn("", () => Apply(mode));
            btn.Tag = "tile"; btn.Margin = new(4,0,4,0); btn.Padding = new(0);
            btn.BorderThickness = new(2); btn.BorderBrush = active ? Accent : Brushes.Transparent;
            btn.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            var presetLabel = TitleText(T(mode),23);
            var presetHeading = new Viewbox { StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left, Child = presetLabel };
            var captionBlock = Stack(presetHeading, Txt(caption,12,"Ink",true));
            captionBlock.VerticalAlignment = VerticalAlignment.Bottom;
            var banner = Banner(presets.Children.Count,110,captionBlock);
            banner.CornerRadius = ((Border)banner.Child).CornerRadius = new(11);
            btn.Content = banner;
            if (config.Count == 0) btn.IsHitTestVisible = btn.Focusable = false;
            presets.Children.Add(btn);
        }
        var intro = Stack(TitleText(T("Preset"),34), presets, Txt(T("Review the changes before saving. You can still adjust individual settings below."),14,"Soft"));
        if (config.Count == 0) intro.Children.Add(Txt(string.Format(T("Run {0} once to generate settings.ini."), PortTitle(port)),14,"Warn"));
        intro.Margin = new(0,0,0,15);
        var heading = TitleText("",32);
        content.Children.Add(intro); content.Children.Add(heading);
        var entries = new List<(string key, string index, Border tile)>();
        void AddRow(string key, string title, string hint, FrameworkElement control, string detail, bool warn = false)
        {
            var text = Stack(Txt(title,16,"Ink",true), Txt(hint,13,warn ? "Warn" : "Soft"));
            text.VerticalAlignment = VerticalAlignment.Center;
            foreach (TextBlock line in text.Children) line.Margin = new(0,0,12,1);
            control.VerticalAlignment = VerticalAlignment.Center;
            var tile = new Border { Child = Split(text, control), ToolTip = detail, Padding = new(0,8,2,8),
                BorderBrush = B("Edge"), BorderThickness = new(0,0,0,1) };
            entries.Add((key,$"{key} {title} {detail}",tile));
        }
        var resolution = config.LastOrDefault(r => r.Key == "resolution");
        var resolutionPreset = CnfSettings.Picture.First(d => d.Key == "resolution");
        var selectedSize = p.PendingResolution.GetValueOrDefault(port) ?? resolution?.Value ?? "default";
        var sizes = resolutionPreset.Values.Concat(resolution?.Setting?.Values ?? []).DistinctBy(x => x.Value);
        var picker = ChoiceButton(T(selectedSize), sizes.Select(x => (x.Value,T(x.Text))), size =>
        {
            RequirePort(port);
            // Let the first-run recommendations finish before applying a manual size.
            if (!File.Exists(settings)) Change(() => p.PendingResolution[port] = size);
            else
            {
                Snapshot(settings);
                CnfIni.Save(settings, resolution?.Section ?? "picture", "resolution", size, resolution?.Value);
                Change(() => p.PendingResolution.Remove(port));
            }
        });
        picker.IsEnabled = PortInstalled(port);
        AddRow("resolution", T("Resolution"), T("Lower resolutions use less video memory."), picker, resolutionPreset.Hint);
        if (larp)
            AddRow("hdr","HDR",T("HDR10 output requires Windows HDR."),
                ChoiceButton(p.Hdr ? T("On") : T("Off"), [("1",T("On")),("0",T("Off"))], v => Change(() => p.Hdr = v == "1")), "AlaskaLauncher / HDR");
        string[] files = larp ? [settings, Path.Combine(Data, "menu_style.ini"), Path.Combine(Runner, "options.ini"), ControlsFile] : [settings];
        foreach (var file in files)
        {
            var rows = Read(file);
            var missing = new List<CnfSetting>();
            if (file == settings && rows.Count == 0)
                foreach (var d in CnfSettings.Picture) rows.Add(new("picture", d.Key, "default", d));
            var filename = Path.GetFileName(file);
            if (filename == "menu_style.ini") missing.AddRange(LarpCitySettings.Menu);
            if (filename == "options.ini") missing.Add(LarpCitySettings.Choice("frame_rate", "FPS", "LARP_FRAME_RATE", "30", "40", "60"));
            if (filename == "options.ini") missing.Add(LarpCitySettings.Choice("stream_budget", "Streaming budget (MiB)", "1–1048576", "default", "2000", "2500", "3000", "4000"));
            if (filename == "controls.ini")
            {
                foreach (var k in new[] { "sensitivity", "ads_sensitivity", "walk_scale", "stick_drag_range" })
                    if (!rows.Any(x => x.Key == k)) rows.Add(new("", k, "", null));
                missing.Add(LarpCitySettings.Choice("vehicle_auto_center", "Vehicle auto-center", "", "auto", "0", "1"));
                foreach (var k in new[] { "invert_y", "wheel_invert", "keyboard_driving", "flight_mouse", "lmb_melee", "enabled" })
                    missing.Add(LarpCitySettings.Choice(k, k.Replace('_', ' '), "", "0", "1"));
            }
            foreach (var m in missing)
                if (!rows.Any(x => x.Key == m.Key)) rows.Add(new("", m.Key, "", m));
            foreach (var r in rows)
            {
                if (r.Key == "resolution") continue;
                if (filename == "controls.ini" && (r.Key == "profile" || LarpCityBindings.Actions.Any(a => a.Key == r.Key || a.Aliases.Contains(r.Key)))) continue;
                var def = filename == "settings.ini" ? Definition(r) : r.Setting ?? missing.FirstOrDefault(x => x.Key == r.Key);
                void SaveValue(string v)
                {
                    RequirePort(port);
                    if (v == "" || (LarpCitySettings.ControlNumbers(r.Key) is { } limits && (!float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var num) || !float.IsFinite(num) || num < limits.Min || num > limits.Max)))
                        throw new ArgumentException(r.Key);
                    Snapshot(file);
                    CnfIni.Save(file, r.Section, r.Key, v, r.Value == "" && !Read(file).Any(x => x.Section == r.Section && x.Key == r.Key) ? null : r.Value);
                    Go(page);
                }
                FrameworkElement control;
                if (def == null)
                {
                    var value = new TextBox { Text = r.Value, Width = 112 };
                    control = Row(value, Btn(T("Save"), () => SaveValue(value.Text.Trim())));
                }
                else
                {
                    var selected = r.Key == "console" ? LarpCitySettings.LaunchConsole(r.Value, GraphicsMemory.DedicatedMiB()) : r.Value;
                    var current = def.Values.FirstOrDefault(x => x.Value == selected).Text;
                    string Display(string text) => text.StartsWith("default (", StringComparison.Ordinal) ? T("default") + text[7..] : T(text);
                    control = ChoiceButton(Display(current ?? (r.Value == "" ? "default" : r.Value)), def.Values.Select(x => (x.Value,Display(x.Text))), SaveValue);
                }
                control.IsEnabled = PortInstalled(port) && (file != settings || config.Count > 0);
                var hint = r.Key switch
                {
                    "console" => T("Series S uses less memory. Series X favors detail."),
                    "display_mode" => T("Switch between windowed and fullscreen modes."),
                    "exposure" => T("Adjust the brightness of the picture."),
                    "stretch" => T("Fill the window even if the aspect ratio changes."),
                    "sync_interval" => T("Number of display refreshes per frame."),
                    "gamma" => T("Adjust the brightness of midtones."),
                    _ => $"{filename}   /   {r.Key}"
                };
                AddRow(r.Key, T(CnfSettings.Picture.Concat(CnfSettings.Untested).FirstOrDefault(d => d.Key == r.Key)?.Label ?? def?.Label ?? r.Key.Replace('_',' ')), hint, control,
                    $"{filename}   /   {r.Section}   {r.Key}" + (p.Language == "en" ? "\n" + def?.Hint : ""), r.Section == "untested");
            }
        }
        string[] order = ["console","resolution","display_mode","hdr","exposure","sync_interval","gamma","stretch"];
        foreach (var e in entries.OrderBy(e => Array.IndexOf(order,e.key) switch { -1 => 100, var i => i }))
            content.Children.Add(e.tile);
        void Filter()
        {
            query = search.Text.Trim();
            bool display = query == "" && section == "Display";
            intro.Visibility = reset.Visibility = display ? Visibility.Visible : Visibility.Collapsed;
            heading.Visibility = display ? Visibility.Collapsed : Visibility.Visible;
            heading.Text = (query == "" ? T(section) : T("Search")).ToUpperInvariant();
            foreach (var e in entries)
                e.tile.Visibility = (query == "" ? Category(e.key) == section : e.index.Contains(query, StringComparison.OrdinalIgnoreCase)) ? Visibility.Visible : Visibility.Collapsed;
            scroll.ScrollToTop();
        }
        Filter(); search.TextChanged += (_, _) => Filter();
    }
    static CnfSetting? Definition(CnfIni.Row row) => row.Setting ?? CnfSettings.Picture.Concat(CnfSettings.Untested).FirstOrDefault(x => x.Key == row.Key);
    void Keys()
    {
        var geroKey = Services.GeroHotkey.Read();
        var port = selectedPort;
        AddGameTabs(true);
        if (port != "LarpCity")
        {
            PortControls(port);
            return;
        }
        if (NeedPort(port)) return;
        var file = ControlsFile;
        var bindings = new LarpCityBindings(Read(file), LarpCityBindings.HasUpdatedFlightBindings(Runner));
        var actions = LarpCityBindings.Actions;
        var top = Row(Square("keyboard"));
        foreach (var profile in new[] { "classic", "modern", "custom" })
            top.Children.Add(Btn(T(profile), () => { Snapshot(file); bindings.Save(file, profile); Go(page); }, profile == bindings.Profile));
        top.Children.Add(Btn(T("Export"), () =>
        {
            var d = new SaveFileDialog { FileName = "controls.ini", Filter = "INI|*.ini" };
            if (d.ShowDialog() == true) File.Copy(file, d.FileName, true);
        }));
        top.Children.Add(Btn(T("Import"), () =>
        {
            if (Pick("INI|*.ini") is not { } import) return;
            var text = File.ReadAllText(import);
            if (!CnfIni.Rows(text).Any(x => actions.Any(a => a.Key == x.Key))) throw new InvalidDataException(import);
            Snapshot(file); CnfIni.Update(file, _ => text); Go(page);
        }));
        Add(Card(top, Txt(T("Select a key to filter. Double-click a value and press a key to record. Use commas for alternatives or none to unbind."), 14, "Soft")));
        var list = new StackPanel();
        var summary = Label("");
        void Show(string key)
        {
            list.Children.Clear(); summary.Text = key == geroKey ? $"GeroMod6    /    {geroKey}" : key;
            foreach (var a in actions.Where(a => key == "" || bindings.Value(a).Split(',', StringSplitOptions.TrimEntries).Contains(key, StringComparer.OrdinalIgnoreCase)))
            {
                var field = new TextBox { Width = 180, Text = bindings.Value(a) };
                bool record = false;
                field.MouseDoubleClick += (_, _) => { record = true; field.SelectAll(); };
                field.PreviewKeyDown += (_, e) =>
                {
                    if (!record) return;
                    e.Handled = true; record = false;
                    field.Text = LarpCityBindings.Token(KeyInterop.VirtualKeyFromKey(e.Key == Key.System ? e.SystemKey : e.Key));
                };
                var buttons = Row(field, Btn(T("Reset"), () => field.Text = a.Modern), Btn(T("Save"), () =>
                {
                    var v = field.Text.Trim();
                    LarpCityBindings.Validate(v);
                    if (v.Contains(',') && !LarpCityBindings.SupportsAlternatives(a.Key)) throw new ArgumentException(a.Key);
                    var conflicts = actions.Where(x => x != a && bindings.Value(x).Split(',', StringSplitOptions.TrimEntries).Intersect(v.Split(',', StringSplitOptions.TrimEntries), StringComparer.OrdinalIgnoreCase).Any(k => k != "none"));
                    if (conflicts.Any() && !Ask(T("Also bound to ") + string.Join(", ", conflicts.Select(c => T(c.Label))))) return;
                    Snapshot(file); bindings.Save(file, "custom", a, v); Go(page);
                }, true));
                var line = new DockPanel(); DockPanel.SetDock(buttons, Dock.Right); line.Children.Add(buttons); line.Children.Add(Txt(T(a.Label), 15, "Ink", true));
                list.Children.Add(line);
            }
        }
        var board = Stack();
        foreach (var keys in new[] { "ESC F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12", "1 2 3 4 5 6 7 8 9 0 BACKSPACE", "TAB Q W E R T Y U I O P", "CAPSLOCK A S D F G H J K L ENTER", "SHIFT Z X C V B N M UP", "CTRL ALT SPACE LEFT DOWN RIGHT", "NUM0 NUM1 NUM2 NUM3 NUM4 NUM5 NUM6 NUM7 NUM8 NUM9", "MOUSE1 MOUSE2 MOUSE3 MOUSE4 MOUSE5" })
        {
            var row = Row();
            foreach (var k in keys.Split(' '))
            {
                var b = Btn(k, () => Show(k)); b.Padding = new(10, 7, 10, 7); b.MinWidth = k=="SPACE" ? 160 : 44;
                if (actions.Any(a => bindings.Value(a).Split(',', StringSplitOptions.TrimEntries).Contains(k, StringComparer.OrdinalIgnoreCase)))
                    b.Foreground = B(k.Length == 1 && "WASD".Contains(k) ? "Info" : "Mint");
                if (k == geroKey) b.Foreground = B("Warn");
                row.Children.Add(b);
            }
            board.Children.Add(row);
        }
        Add(Card(board), Row(Btn(T("All actions"), () => Show("")), summary), Card(list)); Show("");
    }

    static string PortControlLabel(string key) =>
        System.Text.RegularExpressions.Regex.Replace(key, "(?<=[a-z0-9])(?=[A-Z])", " ");

    void PortControls(string port)
    {
        if (NeedPort(port)) return;
        var file = PortControlsFile(port);
        var rows = Read(file);
        var top = Row();
        if (File.Exists(file))
        {
            top.Children.Add(Btn(T("Export"), () =>
            {
                var d = new SaveFileDialog { FileName = Path.GetFileName(file), Filter = "INI|*.ini" };
                if (d.ShowDialog() == true) File.Copy(file, d.FileName, true);
            }));
            top.Children.Add(Btn(T("Import"), () =>
            {
                if (Pick("INI|*.ini") is not { } import) return;
                var text = File.ReadAllText(import);
                if (!CnfIni.Rows(text).Any(x => rows.Any(r => r.Key.Equals(x.Key, StringComparison.OrdinalIgnoreCase))))
                    throw new InvalidDataException(import);
                Snapshot(file); CnfIni.Update(file, _ => text); Go(page);
            }));
        }
        Add(Card(top, Txt(string.Format(T("Key bindings for {0}."), PortTitle(port)), 16, "Ink", true),
            Txt(T("Edit a value and press Save. Use commas for alternatives. The game reloads saved changes."), 14, "Soft"),
            Txt(file, 12, "Soft")));
        if (rows.Count == 0)
        {
            Add(Card(Txt(string.Format(T("Run {0} once to create its bindings file."), PortTitle(port)), 14, "Warn")));
            return;
        }
        var list = new StackPanel();
        foreach (var r in rows)
        {
            var field = new TextBox { Text = r.Value, Width = 230 };
            var buttons = Row(field, Btn(T("Save"), () =>
            {
                RequirePort(port);
                Snapshot(file);
                CnfIni.Save(file, r.Section, r.Key, field.Text.Trim(), r.Value);
                Go(page);
            }, true));
            var line = Split(Txt(PortControlLabel(r.Key), 15, "Ink", true), buttons);
            line.Margin = new(0, 5, 0, 5);
            list.Children.Add(line);
        }
        Add(Card(list));
    }
}
