using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text.Json;
using System.Threading.Channels;

namespace MelonLauncher.Services;

internal enum DiscordStatus { Off, Connecting, Waiting, Rejected, Connected }

internal sealed record DiscordActivity(string Details, string? State, long Started)
{
    internal static DiscordActivity ForSession(bool playing, Func<string, string> translate, long started) =>
        playing ? new(translate("In game") + " · Grand Theft Auto VI", "LarpCity", started)
                : new(translate("In the launcher"), null, started);
}

// Discord's desktop IPC protocol. A single worker owns the pipe, including during app-ID changes.
internal sealed class DiscordPresence : IDisposable
{
    const int Handshake = 0, Frame = 1, Close = 2, Ping = 3, Pong = 4;
    readonly string pipePrefix;
    readonly TimeSpan retryDelay;
    Task worker = Task.CompletedTask;
    CancellationTokenSource? stop;
    Channel<DiscordActivity>? changes;
    string? appId;
    DiscordActivity? last;
    volatile DiscordStatus status;
    public DiscordStatus Status => status;

    public DiscordPresence(string pipePrefix = "discord-ipc-", TimeSpan? retryDelay = null)
    {
        this.pipePrefix = pipePrefix;
        this.retryDelay = retryDelay ?? TimeSpan.FromSeconds(5);
    }

    public static bool ValidId(string? id) =>
        id is { Length: >= 17 and <= 20 } && id[0] != '0' && id.All(char.IsAsciiDigit)
        && ulong.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out _);

    // Called only by the UI thread. Navigation and reconnects must not restart the session clock.
    public void Update(string? id, DiscordActivity activity)
    {
        if (!ValidId(id)) id = null;
        if (appId == id)
        {
            if (id != null && activity != last) changes!.Writer.TryWrite(activity);
            last = activity;
            return;
        }

        appId = id;
        last = activity;
        var previous = worker;
        var old = stop;
        old?.Cancel();
        stop = null;
        changes = null;
        if (id == null)
        {
            status = DiscordStatus.Off;
            worker = FinishAsync(previous, old);
            return;
        }

        status = DiscordStatus.Connecting;
        stop = new();
        var token = stop.Token;
        changes = Channel.CreateBounded<DiscordActivity>(new BoundedChannelOptions(1)
        {
            SingleWriter = true, SingleReader = true, FullMode = BoundedChannelFullMode.DropOldest
        });
        var reader = changes.Reader;
        worker = Task.Run(async () =>
        {
            await FinishAsync(previous, old);
            try { await RunAsync(id, activity, reader, token); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        });
    }

    static async Task FinishAsync(Task previous, CancellationTokenSource? source)
    {
        try { await previous.ConfigureAwait(false); }
        finally { source?.Dispose(); }
    }

    async Task RunAsync(string id, DiscordActivity activity, ChannelReader<DiscordActivity> reader, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                using var pipe = await ConnectAsync(token);
                using var session = CancellationTokenSource.CreateLinkedTokenSource(token);
                var ct = session.Token;
                bool published = false;
                try
                {
                    session.CancelAfter(TimeSpan.FromSeconds(10));
                    await WriteAsync(pipe, Handshake, JsonSerializer.SerializeToUtf8Bytes(new { v = 1, client_id = id }), ct);
                    // Keep the same read across state changes. Cancelling a half-read frame
                    // when the game starts would corrupt the next Discord reply.
                    Task<bool>? changed = null;
                    string? nonce = null;
                    var incoming = ReadFrameAsync(pipe, ct);
                    while (true)
                    {
                        if (changed == null || await Task.WhenAny(changed, incoming) == incoming)
                        {
                            var (op, data) = await incoming;
                            incoming = ReadFrameAsync(pipe, ct);
                            if (op == Ping) await WriteAsync(pipe, Pong, data, ct);
                            if (op != Frame || !MatchesReply(data, nonce, published)) continue;
                            if (published)
                            {
                                session.CancelAfter(Timeout.Infinite);
                                if (!token.IsCancellationRequested) status = DiscordStatus.Connected;
                                nonce = null;
                                changed = reader.WaitToReadAsync(ct).AsTask();
                                continue;
                            }
                        }

                        // Publish on READY and on subsequent launcher/game changes.
                        ct.ThrowIfCancellationRequested();
                        changed = null;
                        while (reader.TryRead(out var latest)) activity = latest;
                        session.CancelAfter(TimeSpan.FromSeconds(10));
                        nonce = Guid.NewGuid().ToString("N");
                        await WriteAsync(pipe, Frame, Command(activity, nonce), ct);
                        published = true;
                    }
                }
                finally
                {
                    session.Cancel();
                    if (published && pipe.IsConnected)
                    {
                        using var timeout = new CancellationTokenSource(500);
                        try { await WriteAsync(pipe, Frame, Command(null, Guid.NewGuid().ToString("N")), timeout.Token); }
                        catch (Exception ex) when (ex is IOException or OperationCanceledException or InvalidOperationException) { }
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or TimeoutException or OperationCanceledException
                or UnauthorizedAccessException or JsonException or InvalidDataException or InvalidOperationException)
            {
                token.ThrowIfCancellationRequested();
                status = ex is InvalidDataException ? DiscordStatus.Rejected : DiscordStatus.Waiting;
                await Task.Delay(retryDelay, token);
            }
        }
    }

    async Task<NamedPipeClientStream> ConnectAsync(CancellationToken token)
    {
        for (int i = 0; i < 10; i++)
        {
            token.ThrowIfCancellationRequested();
            var pipe = new NamedPipeClientStream(".", pipePrefix + i, PipeDirection.InOut,
                PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
            try
            {
                await pipe.ConnectAsync(80, token);
                return pipe;
            }
            catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
            {
                pipe.Dispose();
            }
            catch { pipe.Dispose(); throw; }
        }
        throw new TimeoutException();
    }

    static byte[] Command(DiscordActivity? activity, string nonce)
    {
        int pid = Environment.ProcessId;
        if (activity == null)
            return JsonSerializer.SerializeToUtf8Bytes(new { cmd = "SET_ACTIVITY", args = new { pid }, nonce });
        var fields = new Dictionary<string, object>
        {
            ["type"] = 0, ["details"] = activity.Details, ["timestamps"] = new { start = activity.Started }
        };
        if (activity.State != null) fields["state"] = activity.State;
        return JsonSerializer.SerializeToUtf8Bytes(new { cmd = "SET_ACTIVITY", args = new { pid, activity = fields }, nonce });
    }

    static async Task WriteAsync(Stream pipe, int op, byte[] payload, CancellationToken token)
    {
        byte[] frame = new byte[8 + payload.Length];
        BinaryPrimitives.WriteInt32LittleEndian(frame, op);
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(4), payload.Length);
        payload.CopyTo(frame, 8);
        await pipe.WriteAsync(frame, token);
    }

    static async Task<(int op, byte[] payload)> ReadFrameAsync(Stream pipe, CancellationToken token)
    {
        byte[] header = new byte[8];
        await pipe.ReadExactlyAsync(header, token);
        int op = BinaryPrimitives.ReadInt32LittleEndian(header);
        int size = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(4));
        if (size is < 0 or > 65536 || op is not (Frame or Close or Ping or Pong))
            throw new InvalidDataException();
        byte[] data = new byte[size];
        await pipe.ReadExactlyAsync(data, token);
        if (op == Close)
        {
            if (size > 0)
            {
                using var reason = JsonDocument.Parse(data);
                if (reason.RootElement.TryGetProperty("code", out var code) && code.TryGetInt32(out int number) && number is 4000 or 4007)
                    throw new InvalidDataException();
            }
            throw new IOException("Discord IPC closed");
        }
        return (op, data);
    }

    static bool MatchesReply(byte[] data, string? nonce, bool published)
    {
        using var reply = JsonDocument.Parse(data);
        var root = reply.RootElement;
        string? Field(string key) => root.TryGetProperty(key, out var value) ? value.GetString() : null;
        if (Field("evt") == "ERROR") throw new InvalidDataException();
        if (!published) return Field("evt") == "READY";
        return nonce != null && Field("nonce") == nonce && Field("cmd") == "SET_ACTIVITY";
    }

    public void Dispose()
    {
        stop?.Cancel();
        FinishAsync(worker, stop).Wait(TimeSpan.FromSeconds(1));
        stop = null;
        status = DiscordStatus.Off;
    }
}
