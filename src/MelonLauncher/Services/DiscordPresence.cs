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
                    await WaitForReplyAsync(pipe, null, ct);
                    while (true)
                    {
                        while (reader.TryRead(out var latest)) activity = latest;
                        session.CancelAfter(TimeSpan.FromSeconds(10));
                        var nonce = Guid.NewGuid().ToString("N");
                        await WriteAsync(pipe, Frame, Command(activity, nonce), ct);
                        published = true;
                        await WaitForReplyAsync(pipe, nonce, ct);
                        session.CancelAfter(Timeout.Infinite);
                        if (!token.IsCancellationRequested) status = DiscordStatus.Connected;
                        await WaitForChangeAsync(pipe, reader, ct);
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

    static async Task<JsonDocument> ReceiveAsync(Stream pipe, CancellationToken token)
    {
        byte[] header = new byte[8];
        while (true)
        {
            await pipe.ReadExactlyAsync(header, token);
            int op = BinaryPrimitives.ReadInt32LittleEndian(header);
            int size = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(4));
            if (size is < 0 or > 65536) throw new InvalidDataException();
            byte[] data = new byte[size];
            await pipe.ReadExactlyAsync(data, token);
            switch (op)
            {
                case Frame: return JsonDocument.Parse(data);
                case Ping: await WriteAsync(pipe, Pong, data, token); break;
                case Pong: break;
                case Close: throw new IOException("Discord IPC closed");
                default: throw new InvalidDataException();
            }
        }
    }

    static async Task WaitForReplyAsync(Stream pipe, string? nonce, CancellationToken token)
    {
        while (true)
        {
            using var reply = await ReceiveAsync(pipe, token);
            var root = reply.RootElement;
            string? Field(string key) => root.TryGetProperty(key, out var value) ? value.GetString() : null;
            if (Field("evt") == "ERROR") throw new InvalidDataException();
            if (nonce == null ? Field("evt") == "READY" : Field("nonce") == nonce && Field("cmd") == "SET_ACTIVITY") return;
        }
    }

    // Keep servicing Discord pings even if the user spends hours in one activity.
    static async Task WaitForChangeAsync(Stream pipe, ChannelReader<DiscordActivity> reader, CancellationToken token)
    {
        using var idle = CancellationTokenSource.CreateLinkedTokenSource(token);
        var changed = reader.WaitToReadAsync(idle.Token).AsTask();
        try
        {
            while (!changed.IsCompleted)
            {
                var incoming = ReceiveAsync(pipe, idle.Token);
                if (await Task.WhenAny(changed, incoming) == changed) idle.Cancel();
                try { using var ignored = await incoming; }
                catch (OperationCanceledException) when (changed.IsCompleted) { break; }
            }
            token.ThrowIfCancellationRequested();
        }
        finally { idle.Cancel(); }
    }

    public void Dispose()
    {
        stop?.Cancel();
        FinishAsync(worker, stop).Wait(TimeSpan.FromSeconds(1));
        stop = null;
        status = DiscordStatus.Off;
    }
}
