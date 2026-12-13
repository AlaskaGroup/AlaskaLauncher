using System.Windows.Threading;

namespace MelonLauncher;

public partial class MainWindow
{
    readonly DiscordPresence discord = new();
    long activityStart = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    bool inGame;

    void SetGameActivity(bool active)
    {
        if (inGame == active) return;
        inGame = active;
        activityStart = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        SyncDiscord();
    }

    void SyncDiscord() => discord.Update(p.DiscordEnabled ? p.DiscordApplicationId : null,
        DiscordActivity.ForSession(inGame, T, activityStart));

    StackPanel DiscordSettings()
    {
        var input = new TextBox { Width = 205, Text = p.DiscordApplicationId, ToolTip = "Discord Application ID" };
        System.Windows.Automation.AutomationProperties.SetName(input, "Discord Application ID");
        var status = Txt("", 13, "Soft");
        var indicator = new Border { VerticalAlignment = VerticalAlignment.Center };
        var actions = Row();
        bool invalid = false;
        input.TextChanged += (_, _) => invalid = false;
        void RefreshStatus()
        {
            status.Text = !DiscordPresence.ValidId(p.DiscordApplicationId) ? T("Enter an Application ID to enable Discord.") :
                discord.Status switch
                {
                    DiscordStatus.Connecting => T("Connecting to Discord…"),
                    DiscordStatus.Waiting => T("Waiting for Discord desktop. Retrying automatically."),
                    DiscordStatus.Connected => T("Discord confirmed the activity.") + "   ·   " +
                        (inGame ? T("In game") + " · Grand Theft Auto VI · LarpCity" : T("In the launcher")),
                    DiscordStatus.Rejected => T("Discord rejected the activity. Check your Application ID."),
                    _ => T("Off")
                };
            status.Foreground = B(discord.Status switch
            {
                DiscordStatus.Connected => "Good", DiscordStatus.Rejected => "Warn", _ => "Soft"
            });
        }
        void Apply(string id, bool enabled)
        {
            id = id.Trim();
            if ((enabled || id != "") && !DiscordPresence.ValidId(id))
            {
                invalid = true;
                status.Text = T("Use the numeric Application ID, not a token or secret.");
                status.Foreground = B("Warn");
                input.Focus();
                return;
            }
            var previous = (p.DiscordApplicationId, p.DiscordEnabled);
            p.DiscordApplicationId = id;
            p.DiscordEnabled = enabled;
            try { Save(); }
            catch { (p.DiscordApplicationId, p.DiscordEnabled) = previous; throw; }
            SyncDiscord();
            invalid = false;
            input.Text = id;
            Render();
        }
        void Render()
        {
            bool configured = DiscordPresence.ValidId(p.DiscordApplicationId);
            var toggle = Switch(p.DiscordEnabled, "Discord Rich Presence",
                () => Apply(p.DiscordApplicationId, !p.DiscordEnabled));
            toggle.IsEnabled = configured;
            indicator.Child = toggle;
            actions.Children.Clear();
            actions.Children.Add(input);
            actions.Children.Add(Btn(p.DiscordEnabled ? T("Save") : T("Save and enable"), () => Apply(input.Text, true), true));
            if (configured) actions.Children.Add(ActionLink(T("Clear"), () => Apply("", false)));
            RefreshStatus();
        }
        Render();
        var link = ActionLink("Discord Developer Portal  ↗", () => Open("https://discord.com/developers/applications"));
        link.HorizontalAlignment = HorizontalAlignment.Left;
        var panel = Stack(
            Option("\uE8F2", "Discord Rich Presence", indicator,
                T("Share launcher or game activity and elapsed time with Discord.")),
            status,
            Txt(T("Create a MelonLauncher application, then copy its Application ID from General Information."), 13, "Soft"),
            link, Heading("Application ID", 13), actions,
            Txt(T("Enable activity sharing in the Discord desktop app."), 12, "Soft"));
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => { if (!invalid) RefreshStatus(); };
        panel.Loaded += (_, _) => timer.Start();
        panel.Unloaded += (_, _) => timer.Stop();
        return panel;
    }
}
