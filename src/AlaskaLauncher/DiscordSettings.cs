using System.Windows.Threading;

namespace AlaskaLauncher;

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

    void SyncDiscord() => discord.Update(p.DiscordEnabled,
        DiscordActivity.ForSession(inGame, T, activityStart, p.UseVodka));

    StackPanel DiscordSettings()
    {
        var status = Txt("", 13, "Soft");
        var indicator = new Border { VerticalAlignment = VerticalAlignment.Center };
        void RefreshStatus()
        {
            status.Text = discord.Status switch
            {
                DiscordStatus.Connecting => T("Connecting to Discord…"),
                DiscordStatus.Waiting => T("Waiting for Discord desktop. Retrying automatically."),
                DiscordStatus.Connected => T("Discord confirmed the activity.") + "   ·   " +
                    (inGame ? T("In game") + " · Grand Theft Auto VI · " + (p.UseVodka ? "Vodka" : "LarpCity") : T("Idling in the launcher")),
                DiscordStatus.Rejected => T("Discord rejected the activity."),
                _ => T("Off")
            };
            status.Foreground = B(discord.Status switch
            {
                DiscordStatus.Connected => "Good", DiscordStatus.Rejected => "Warn", _ => "Soft"
            });
        }
        void Toggle()
        {
            p.DiscordEnabled = !p.DiscordEnabled;
            try { Save(); }
            catch { p.DiscordEnabled = !p.DiscordEnabled; throw; }
            SyncDiscord();
            Render();
        }
        void Render()
        {
            indicator.Child = Switch(p.DiscordEnabled, "Discord Rich Presence", Toggle);
            RefreshStatus();
        }
        Render();
        var panel = Stack(
            Option("comment-dots", "Discord Rich Presence", indicator,
                T("Share launcher or game activity and elapsed time with Discord.")),
            status,
            Txt(T("Enable activity sharing in the Discord desktop app."), 12, "Soft"));
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => RefreshStatus();
        panel.Loaded += (_, _) => timer.Start();
        panel.Unloaded += (_, _) => timer.Stop();
        return panel;
    }
}
