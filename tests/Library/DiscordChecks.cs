using MelonLauncher.Services;
using System.Buffers.Binary;
using System.IO.Pipes;
using System.Text.Json;

internal static class DiscordChecks
{
    const string Id = "123456789012345678";

    public static async Task Run(string path, Action<bool, string> check)
    {
        check(!DiscordPresence.ValidId("1234") && !DiscordPresence.ValidId(null)
            && !DiscordPresence.ValidId("1a3456789012345678") && !DiscordPresence.ValidId("99999999999999999999"),
            "Discord ID validation");
        Preferences.Write(path, new Preferences { DiscordApplicationId = "invalid", DiscordEnabled = true });
        check(!Preferences.Load(path).DiscordEnabled, "no Discord activity without valid configuration");
        Preferences.Write(path, new Preferences { DiscordApplicationId = Id, DiscordEnabled = true });
        check(Preferences.Load(path) is { DiscordApplicationId: Id, DiscordEnabled: true }, "persist Discord settings");

        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var token = limit.Token;
        string prefix = "melon-test-" + Guid.NewGuid().ToString("N") + "-";
        // Never contact a real Discord client, including on a developer machine.
        NamedPipeServerStream Server() => new(prefix + "1", PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        using var client = new DiscordPresence(prefix, TimeSpan.FromMilliseconds(75));
        var words = new LanguageCatalog();
        string Translate(string key) => words.Translate("hu", key);
        var launcher = DiscordActivity.ForSession(false, Translate, 100);
        var game = DiscordActivity.ForSession(true, Translate, 200);

        async Task<JsonElement> Read(Stream pipe, int expected = 1)
        {
            var header = new byte[8];
            await pipe.ReadExactlyAsync(header, token);
            if (BinaryPrimitives.ReadInt32LittleEndian(header) != expected) throw new InvalidDataException("Discord opcode");
            var length = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(4));
            if (length is < 1 or > 8192) throw new InvalidDataException("Discord frame size");
            var payload = new byte[length];
            await pipe.ReadExactlyAsync(payload, token);
            return JsonSerializer.Deserialize<JsonElement>(payload);
        }
        async Task Send(Stream pipe, object body, int op = 1)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(body);
            var header = new byte[8];
            BinaryPrimitives.WriteInt32LittleEndian(header, op);
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(4), bytes.Length);
            await pipe.WriteAsync(header.AsMemory(0,3),token);
            await pipe.WriteAsync(header.AsMemory(3),token);
            await pipe.WriteAsync(bytes,token);
        }
        async Task Accept(NamedPipeServerStream server)
        {
            await server.WaitForConnectionAsync(token);
            var hello = await Read(server, 0);
            check(hello.GetProperty("client_id").GetString() == Id && hello.GetProperty("v").GetInt32() == 1, "Discord handshake");
            await Send(server, new { cmd = "DISPATCH", evt = "READY" });
        }
        async Task Published(Stream pipe, bool playing, long start, bool fragmentedPing = false)
        {
            var request = await Read(pipe);
            var args = request.GetProperty("args");
            var activity = args.GetProperty("activity");
            check(request.GetProperty("cmd").GetString() == "SET_ACTIVITY" && args.GetProperty("pid").GetInt32() == Environment.ProcessId &&
                activity.GetProperty("timestamps").GetProperty("start").GetInt64() == start &&
                activity.GetProperty("details").GetString() == (playing ? "Játékban · Grand Theft Auto VI" : "A launcherben") &&
                (playing ? activity.GetProperty("state").GetString() == "LarpCity" : !activity.TryGetProperty("state", out _)),
                playing ? "Discord in game with runner and elapsed time" : "Discord in launcher");
            if (fragmentedPing)
            {
                await pipe.WriteAsync(new byte[]{ 0, 2, 0, 0, 0, 123, 125 }, token);
                check((await Read(pipe, 4)).ValueKind == JsonValueKind.Object, "Discord split ping across activity update");
            }
            await Send(pipe, new { cmd = "SET_ACTIVITY", nonce = request.GetProperty("nonce").GetString() });
            while (client.Status != DiscordStatus.Connected) await Task.Delay(10, token);
        }
        async Task Cleared(Stream pipe)
        {
            var request = await Read(pipe);
            var args = request.GetProperty("args");
            check(request.GetProperty("cmd").GetString() == "SET_ACTIVITY" &&
                args.GetProperty("pid").GetInt32() == Environment.ProcessId && !args.TryGetProperty("activity", out _), "Discord cleared");
        }

        client.Update(null, launcher);
        check(client.Status == DiscordStatus.Off, "Discord off by default");
        using (var first = Server())
        {
            client.Update(Id, launcher);
            await Accept(first);
            await Published(first, false, 100);
            await Send(first, new { ping = 42 }, 3);
            check((await Read(first, 4)).GetProperty("ping").GetInt32() == 42, "Discord responds to idle ping");
            // Start a ping before the state transition and finish it after the game update.
            await first.WriteAsync(new byte[]{ 3, 0, 0 }, token);
            client.Update(Id, launcher);
            client.Update(Id, game);
            await Published(first, true, 200, fragmentedPing: true);
        }
        using (var second = Server())
        {
            await Accept(second);
            await Published(second, true, 200);
            client.Update(Id, launcher with { Started = 300 });
            await Published(second, false, 300);
            client.Update(null, launcher);
            await Cleared(second);
        }
        using (var rejected = Server())
        {
            client.Update(Id, launcher);
            await rejected.WaitForConnectionAsync(token);
            await Read(rejected, 0);
            await Send(rejected, new { code = 4000, message = "invalid client" }, 2);
            while (client.Status != DiscordStatus.Rejected) await Task.Delay(10, token);
            client.Update(null, launcher);
            check(client.Status == DiscordStatus.Off, "Discord rejection and opt-out");
        }
        using (var third = Server())
        {
            client.Update(Id, launcher);
            await Accept(third);
            await Published(third, false, 100);
            var clear = Cleared(third);
            client.Dispose();
            await clear;
        }
    }
}
