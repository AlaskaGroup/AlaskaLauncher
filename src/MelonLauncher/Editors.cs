using System.Windows.Input;
using System.Globalization;
namespace MelonLauncher;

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
    bool NeedRunner()
    {
        if (Installed) return false;
        Add(Card(Txt(T("Install or locate LarpCity to edit its files.", "A szerkesztéshez előbb válaszd ki a LarpCity mappáját.")),
            Btn(T("Versions", "Verziók"), () => Go("Versions")))); return true;
    }
    string section = "settings.ini";
    string ControlsFile => new[] { Runner, Data, Path.Combine(Runner, "bin") }.Select(x => Path.Combine(x, "controls.ini")).FirstOrDefault(File.Exists) ?? Path.Combine(Runner, "controls.ini");
    void SettingsPage()
    {
        if (NeedRunner()) return;
        var search = new TextBox { Width = 195, ToolTip = T("Search settings", "Beállítás keresése") };
        var bar = Row(search);
        foreach (var name in new[] { "settings.ini", "menu_style.ini", "options.ini", "controls.ini" })
            bar.Children.Add(Btn(name, () => { section = name; Go(page); }, name == section));
        Add(bar, Txt(T("Search by name or key. Saved changes apply next launch. Hover for details.", "Keresés név vagy kulcs alapján. A mentett beállítások a következő indításkor lépnek életbe. Részletek az egérmutató alatt."), 13, "Soft"));
        var settings = Path.Combine(Data, "settings.ini");
        var config = Read(settings);
        if (section == "settings.ini")
        {
            var presets = Row();
            foreach (var mode in new[] { "default", "quality", "balanced", "performance" })
                presets.Children.Add(Btn(mode.ToUpperInvariant(), () =>
                {
                    var edits = config.Where(x => x.Key is "upscaler_mode" or "motion_blur" or "texture_detail")
                        .Select(x => (row: x, value: mode == "default" ? "default" : x.Key switch
                        {
                            "upscaler_mode" => mode,
                            "motion_blur" => "off",
                            _ => mode == "performance" ? "1 level down" : "full"
                        }))
                        .Where(x => Definition(x.row)?.Values.Any(v => v.Value == x.value) == true).ToArray();
                    if (edits.Length == 0) throw new IOException(T("No supported settings yet. Run the game first.", "Nincs támogatott beállítás. Indítsd el előbb a játékot."));
                    if (!Ask(string.Join("\n", edits.Select(x => x.row.Key + " = " + x.value)))) return;
                    Snapshot(settings);
                    foreach (var (row, v) in edits) CnfIni.Save(settings, row.Section, row.Key, v, row.Value);
                    Go(page);
                }));
            Add(presets);
            if (config.Count == 0) Add(Txt(T("Run LarpCity once to generate settings.ini.", "A settings.ini létrehozásához indítsd el a LarpCityt."), 14, "Warn"));
        }
        var entries = new List<(FrameworkElement tile, string file, string index)>();
        foreach (var file in new[] { settings, Path.Combine(Data, "menu_style.ini"), Path.Combine(Runner, "options.ini"), ControlsFile })
        {
            var rows = Read(file);
            var missing = new List<CnfSetting>();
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
                if (filename == "controls.ini" && (r.Key == "profile" || LarpCityBindings.Actions.Any(a => a.Key == r.Key || a.Aliases.Contains(r.Key)))) continue;
                var def = filename == "settings.ini" ? Definition(r) : r.Setting ?? missing.FirstOrDefault(x => x.Key == r.Key);
                var value = new TextBox { Text = r.Value, Width = 155 };
                var choices = new ComboBox { Width = 155, Margin = new(0, 4, 8, 4), Padding = new(8), VerticalAlignment = VerticalAlignment.Center };
                if (def != null)
                {
                    foreach (var v in def.Values) choices.Items.Add(new ComboBoxItem { Content = v.Text, Tag = v.Value, IsSelected = v.Value == r.Value });
                    if (choices.SelectedIndex == -1) choices.SelectedIndex = choices.Items.Add(new ComboBoxItem { Content = r.Value == "" ? "—" : r.Value, Tag = r.Value });
                }
                var actions = Row(def == null ? value : choices, Btn(T("Save", "Mentés"), () =>
                {
                    var v = def == null ? value.Text.Trim() : (string)((ComboBoxItem)choices.SelectedItem).Tag;
                    if (v == "" || (LarpCitySettings.ControlNumbers(r.Key) is { } limits && (!float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var num) || !float.IsFinite(num) || num < limits.Min || num > limits.Max)))
                        throw new ArgumentException(r.Key);
                    Snapshot(file);
                    CnfIni.Save(file, r.Section, r.Key, v, r.Value == "" && !Read(file).Any(x => x.Section == r.Section && x.Key == r.Key) ? null : r.Value);
                    Go(page);
                }));
                var line = new DockPanel(); DockPanel.SetDock(actions, Dock.Right); line.Children.Add(actions);
                line.Children.Add(Stack(Txt(def?.Label ?? r.Key, 15, "Ink", true), Txt($"{filename}   /   {r.Section}   {r.Key}", 12, r.Section == "untested" ? "Warn" : "Soft")));
                var tile = Card(line); tile.Padding = new(14, 6, 8, 6); tile.ToolTip = def?.Hint;
                entries.Add((tile, filename, $"{r.Key} {r.Section} {def?.Label}")); Add(tile);
            }
        }
        void Filter()
        {
            foreach (var e in entries) e.tile.Visibility = (search.Text.Length == 0 ? e.file == section : e.index.Contains(search.Text, StringComparison.OrdinalIgnoreCase)) ? Visibility.Visible : Visibility.Collapsed;
        }
        Filter(); search.TextChanged += (_, _) => Filter();
    }
    static CnfSetting? Definition(CnfIni.Row row) => row.Setting ?? CnfSettings.Picture.Concat(CnfSettings.Untested).FirstOrDefault(x => x.Key == row.Key);
    void Keys()
    {
        if (NeedRunner()) return;
        var file = ControlsFile;
        var bindings = new LarpCityBindings(Read(file), LarpCityBindings.HasUpdatedFlightBindings(Runner));
        var actions = LarpCityBindings.Actions;
        var top = Row(Label(bindings.Profile));
        foreach (var profile in new[] { "classic", "modern", "custom" })
            top.Children.Add(Btn(profile, () => { Snapshot(file); bindings.Save(file, profile); Go(page); }, profile == bindings.Profile));
        top.Children.Add(Btn(T("Export", "Exportálás"), () =>
        {
            var d = new SaveFileDialog { FileName = "controls.ini", Filter = "INI|*.ini" };
            if (d.ShowDialog() == true) File.Copy(file, d.FileName, true);
        }));
        top.Children.Add(Btn(T("Import", "Importálás"), () =>
        {
            if (Pick("INI|*.ini") is not { } import) return;
            var text = File.ReadAllText(import);
            if (!CnfIni.Rows(text).Any(x => actions.Any(a => a.Key == x.Key))) throw new InvalidDataException(import);
            Snapshot(file); CnfIni.Update(file, _ => text); Go(page);
        }));
        Add(top, Txt(T("Select a key to filter. Double-click a value and press a key to record. Use commas for alternatives or none to unbind.", "Szűrés billentyűvel. Dupla kattintás után nyomj le egy gombot. Alternatívák vesszővel, törléshez none."), 14, "Soft"));
        var list = new StackPanel();
        var summary = Label("");
        void Show(string key)
        {
            list.Children.Clear(); summary.Text = key == "F12" ? "GeroMod6    /    F12" : key;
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
                var buttons = Row(field, Btn(T("Reset", "Alaphelyzet"), () => field.Text = a.Modern), Btn(T("Save", "Mentés"), () =>
                {
                    var v = field.Text.Trim();
                    LarpCityBindings.Validate(v);
                    if (v.Contains(',') && !LarpCityBindings.SupportsAlternatives(a.Key)) throw new ArgumentException(a.Key);
                    var conflicts = actions.Where(x => x != a && bindings.Value(x).Split(',', StringSplitOptions.TrimEntries).Intersect(v.Split(',', StringSplitOptions.TrimEntries), StringComparer.OrdinalIgnoreCase).Any(k => k != "none"));
                    if (conflicts.Any() && !Ask(T("Also bound to ", "Más műveletek is használják: ") + string.Join(", ", conflicts.Select(c => c.Label)))) return;
                    Snapshot(file); bindings.Save(file, "custom", a, v); Go(page);
                }, true));
                var line = new DockPanel(); DockPanel.SetDock(buttons, Dock.Right); line.Children.Add(buttons); line.Children.Add(Txt(a.Label, 15, "Ink", true));
                list.Children.Add(line);
            }
        }
        var board = Stack();
        foreach (var keys in new[] { "ESC F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12", "1 2 3 4 5 6 7 8 9 0 BACKSPACE", "TAB Q W E R T Y U I O P", "CAPSLOCK A S D F G H J K L ENTER", "SHIFT Z X C V B N M UP", "CTRL ALT SPACE LEFT DOWN RIGHT MOUSE1 MOUSE2 MOUSE3 MOUSE4 MOUSE5", "NUM0 NUM1 NUM2 NUM3 NUM4 NUM5 NUM6 NUM7 NUM8 NUM9" })
        {
            var row = Row();
            foreach (var k in keys.Split(' '))
            {
                var b = Btn(k, () => Show(k)); b.Padding = new(11, 7, 11, 7); b.MinWidth = 39;
                if (actions.Any(a => bindings.Value(a).Split(',', StringSplitOptions.TrimEntries).Contains(k, StringComparer.OrdinalIgnoreCase)))
                    b.Foreground = B(k.Length == 1 && "WASD".Contains(k) ? "Info" : "Mint");
                if (k == "F12") b.Foreground = B("Warn");
                row.Children.Add(b);
            }
            board.Children.Add(row);
        }
        Add(Card(board), Row(Btn(T("All actions", "Összes művelet"), () => Show("")), summary), Card(list)); Show("");
    }
}
