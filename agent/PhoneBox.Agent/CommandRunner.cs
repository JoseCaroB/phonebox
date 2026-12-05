using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;

namespace PhoneBox.Agent;

public sealed record CommandResult(string Output, long At, bool Ok, bool Running, double DurationMs);

/// <summary>
/// Runs the PowerShell commands of "command" widgets. Commands live only in config.json on this PC; the phone
/// asks for a widget by page and widget id and gets the cached output. A command runs at most once per its
/// interval, and only while a phone is actually looking at it; one set to "run only when tapped", and every entry of a
/// Command palette, runs only when the phone asks for it (<c>force</c>), never by itself. While a command runs the
/// phone sees the end of its output so far and can stop it.
/// </summary>
/// <summary>One entry of a Command palette widget: what the phone shows, and what stays on this computer.</summary>
/// <param name="TakesArg">The command reads <c>PB_ARG</c>, so the phone asks for a text before it runs.</param>
public sealed record PaletteItem(string Label, string Command, bool TakesArg);

/// <summary>Settings › a command's Test button: the command as typed, not yet saved.</summary>
public sealed record CommandTestRequest(string? Command, int? Timeout, string? Arg);

public sealed class CommandRunner(ConfigStore cfg, ILogger<CommandRunner> log)
{
    private const int MaxOutput = 8000;
    internal const int DefaultTimeoutSec = 20, MaxTimeoutSec = 600;
    /// <summary>The longest text the phone may hand a palette command (in the PB_ARG environment variable).</summary>
    internal const int MaxArg = 500;
    /// <summary>The environment variable a palette command reads its text from. Never pasted into the command line.</summary>
    internal const string ArgVariable = "PB_ARG";
    private readonly ConcurrentDictionary<string, CommandResult> _results = new();
    private readonly ConcurrentDictionary<string, byte> _running = new();
    // a run in progress: its output so far, and the way to stop it
    private readonly ConcurrentDictionary<string, LiveRun> _live = new();

    private sealed class LiveRun
    {
        public readonly Stopwatch Clock = Stopwatch.StartNew();
        public readonly CancellationTokenSource Stop = new();
        public volatile Func<string>? Peek;
    }

    /// <returns>The cached result (possibly stale or empty while the first run is in progress), or null if there is no such widget.</returns>
    public CommandResult? Get(string pageId, string widgetId, bool force = false) => Get(pageId, widgetId, force, null, null);

    /// <summary>
    /// The same for one entry of a Command palette (<paramref name="item"/>, from 0), which runs only when asked to
    /// (<paramref name="force"/>), with the text the phone typed in <paramref name="arg"/> when the entry takes one.
    /// </summary>
    public CommandResult? Get(string pageId, string widgetId, bool force, int? item, string? arg)
    {
        var w = FindWidget(pageId, widgetId);
        if (w is null) return null;
        var palette = w.Type == "palette";
        if (palette != item is not null) return null;
        PaletteItem? entry = null;
        if (palette && (entry = Palette(w).ElementAtOrDefault(item!.Value)) is null) return null;
        if (item is < 0) return null;
        var command = entry?.Command ?? ResolveCommand(w);
        var interval = Math.Clamp(w.Int("interval") ?? 30, 5, 86400);
        var prefix = $"{pageId}/{widgetId}:";
        var key = $"{prefix}{item}:{command.GetHashCode()}";
        // Drop the results of commands this widget no longer has. Against the settings as they are now, not the ones
        // this request read: a request that read an older command must not evict the result of the current one.
        var live = FindWidget(pageId, widgetId) is { } current ? LiveKeys(pageId, widgetId, current) : [];
        foreach (var k in _results.Keys)
            if (k.StartsWith(prefix, StringComparison.Ordinal) && k != key && !live.Contains(k))
                _results.TryRemove(k, out _);

        var cached = _results.GetValueOrDefault(key);
        var now = Now();
        // "run only when tapped": a command that changes something must not repeat because the page is open
        var manual = palette || w.Bool("manual") == true;
        var stale = !manual && (cached is null || now - cached.At < 0 || now - cached.At >= interval * 1000L);
        var timeout = TimeSpan.FromSeconds(Math.Clamp(w.Int("timeout") ?? DefaultTimeoutSec, 1, MaxTimeoutSec));
        if (arg is not null && (entry is not { TakesArg: true } || arg.Length > MaxArg || arg.Any(char.IsControl))) arg = null;
        if ((stale || force) && command.Trim() != "" && _running.TryAdd(key, 0))
        {
            var run = new LiveRun();
            _live[key] = run;
            _ = StartWorker(async () =>
            {
                try
                {
                    // Checked again when the worker starts: the page may have been hidden, or the command changed,
                    // while this run waited to be scheduled. Checked once more for its result (below).
                    if (!StillCurrent(pageId, widgetId, item, command)) return;
                    var name = entry?.Label ?? (w.Str("title") is { Length: > 0 } title ? title : widgetId);
                    log.LogInformation("command widget {Page}/{Widget} runs ({Why})", pageId, widgetId, force ? "tapped on the phone" : "its interval");
                    if (force) ActionLog.Add("command", name, arg is { Length: > 0 } ? "tapped on the phone, with: " + arg : "tapped on the phone");
                    var res = await RunAsync(command, timeout, run, entry is { TakesArg: true } ? arg ?? "" : null);
                    if (StillCurrent(pageId, widgetId, item, command))
                        _results[key] = res;
                }
                finally { _live.TryRemove(key, out _); _running.TryRemove(key, out _); run.Stop.Dispose(); }
            });
        }
        var running = _running.ContainsKey(key);
        // while it runs the phone sees the end of the output so far, and for how long it has run
        // (a quick command that repeats by itself keeps showing its last result meanwhile, so it does not flicker)
        if (running && _live.TryGetValue(key, out var going) && going.Peek is { } peek && (cached is null || manual || going.Clock.ElapsedMilliseconds >= 1500))
            return new CommandResult(TailOutput(peek().TrimEnd(), MaxOutput), cached?.At ?? 0, true, true, going.Clock.Elapsed.TotalMilliseconds);
        return cached is null
            ? new CommandResult(command.Trim() == "" ? "(no command)" : "", 0, true, running, 0)
            : cached with { Running = running };
    }

    /// <summary>Stops a run in progress (the phone's Stop button). False when nothing of that widget is running.</summary>
    public bool Cancel(string pageId, string widgetId, int? item = null)
    {
        var prefix = $"{pageId}/{widgetId}:{item}:";
        var stopped = false;
        foreach (var (key, run) in _live)
        {
            if (!key.StartsWith(prefix, StringComparison.Ordinal)) continue;
            try { run.Stop.Cancel(); stopped = true; } catch (ObjectDisposedException) { /* it ended by itself just now */ }
        }
        if (stopped) ActionLog.Add("command", FindWidget(pageId, widgetId) is { } w ? Name(w, item) : widgetId, "stopped from the phone", ok: false);
        return stopped;
    }

    private string Name(WidgetConfig w, int? item) =>
        item is { } i && Palette(w).ElementAtOrDefault(i) is { } entry ? entry.Label : w.Str("title") is { Length: > 0 } title ? title : w.Id;

    /// <summary>
    /// Runs a command once for Settings (the Test button beside a command), without a widget: the settings page shows
    /// what it would print before it is saved. Local port only; never reachable from a phone.
    /// </summary>
    public Task<CommandResult> TestAsync(string command, int? timeoutSec, string? arg = null) =>
        RunAsync(command, TimeSpan.FromSeconds(Math.Clamp(timeoutSec ?? DefaultTimeoutSec, 1, MaxTimeoutSec)), new LiveRun(), arg);

    /// <summary>Starts a command run in the background; tests replace it to hold a run between its request and its start.</summary>
    internal Func<Func<Task>, Task> StartWorker { get; init; } = work => Task.Run(work);

    private bool StillCurrent(string pageId, string widgetId, int? item, string command) =>
        FindWidget(pageId, widgetId) is { } live && (item is { } i ? Palette(live).ElementAtOrDefault(i)?.Command : ResolveCommand(live)) == command;

    private static HashSet<string> LiveKeys(string pageId, string widgetId, WidgetConfig w)
    {
        var prefix = $"{pageId}/{widgetId}:";
        return w.Type == "palette"
            ? Palette(w).Select((e, i) => $"{prefix}{i}:{e.Command.GetHashCode()}").ToHashSet()
            : [$"{prefix}:{ResolveCommand(w).GetHashCode()}"];
    }

    private WidgetConfig? FindWidget(string pageId, string widgetId) =>
        cfg.Get().Pages.FirstOrDefault(p => p.Enabled && p.Id == pageId)?.Widgets?.FirstOrDefault(x => x.Id == widgetId && x.Type is "command" or "palette");

    private static string ResolveCommand(WidgetConfig w) =>
        (!OperatingSystem.IsWindows() && w.Str("commandUnix") is { } unix && !string.IsNullOrWhiteSpace(unix) ? unix : null) ?? w.Str("command") ?? "";

    /// <summary>The most entries a palette shows.</summary>
    internal const int MaxPalette = 40;

    /// <summary>
    /// A Command palette's entries, from its "commands" option: one per line, "Label = command". A line without a
    /// label or a command is skipped, so the numbers the phone sends count only real entries.
    /// </summary>
    internal static List<PaletteItem> Palette(WidgetConfig w)
    {
        var list = new List<PaletteItem>();
        if (w.Opt("commands") is not { ValueKind: System.Text.Json.JsonValueKind.Array } lines) return list;
        foreach (var line in lines.EnumerateArray())
        {
            if (line.ValueKind != System.Text.Json.JsonValueKind.String || list.Count >= MaxPalette) continue;
            var text = line.GetString()!;
            var eq = text.IndexOf('=');
            if (eq <= 0) continue;
            var label = text[..eq].Trim();
            var command = text[(eq + 1)..].Trim();
            if (label.Length == 0 || command.Length == 0) continue;
            list.Add(new PaletteItem(label.Length > 60 ? label[..60] : label, command, command.Contains(ArgVariable, StringComparison.Ordinal)));
        }
        return list;
    }

    private async Task<CommandResult> RunAsync(string command, TimeSpan timeout, LiveRun live, string? arg = null)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var shell = OperatingSystem.IsWindows() ? "powershell.exe" : OperatingSystem.IsMacOS() ? "/bin/zsh" : File.Exists("/bin/bash") ? "/bin/bash" : "/bin/sh";
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var psi = new ProcessStartInfo(shell)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                WorkingDirectory = Directory.Exists(home) ? home : AppPaths.NeutralCwd,
            };
            // what the phone typed reaches the command as a variable's value, never as part of the command line: the
            // command decides what to do with $env:PB_ARG, and a quote or a semicolon in it is only text
            if (arg is not null) psi.Environment[ArgVariable] = arg;
            string[] args = OperatingSystem.IsWindows()
                ? ["-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-Command",
                   "[Console]::OutputEncoding=[Text.Encoding]::UTF8; $ProgressPreference='SilentlyContinue'; " + command]
                : ["-lc", command]; // login shell: the user's PATH (docker, brew…) is available
            foreach (var a in args) psi.ArgumentList.Add(a);
            using var p = Process.Start(psi)!;
            var stdout = new Capture();
            var stderr = new Capture();
            var pumps = Task.WhenAll(stdout.Pump(p.StandardOutput.BaseStream), stderr.Pump(p.StandardError.BaseStream));
            live.Peek = () => stdout.Tail() is { Length: > 0 } soFar ? soFar : stderr.Tail();
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(live.Stop.Token);
            cts.CancelAfter(timeout);
            try { await p.WaitForExitAsync(cts.Token); }
            catch (OperationCanceledException)
            {
                try { p.Kill(entireProcessTree: true); } catch { }
                var stoppedByPhone = live.Stop.IsCancellationRequested;
                var soFar = stdout.Tail().TrimEnd();
                var why = stoppedByPhone ? "stopped" : $"timed out after {timeout.TotalSeconds:0} s";
                // what it printed before it was stopped is kept above the reason; a run that printed nothing reads as before
                return new CommandResult(soFar.Length == 0 ? why : TailOutput(soFar, MaxOutput - 64) + "\n— " + why, Now(), false, false, sw.Elapsed.TotalMilliseconds);
            }
            // The shell is done. A process it left running in the background (start /b, cmd &) inherits the output pipe
            // and may keep it open for ever: wait a moment for the rest of the output, not for that process.
            await Task.WhenAny(pumps, Task.Delay(TimeSpan.FromSeconds(1)));
            var output = stdout.Text().TrimEnd();
            var err = stderr.Text().Trim();
            var ok = p.ExitCode == 0;
            if (output == "" && err != "") output = err;
            output = TruncateOutput(output, MaxOutput);
            return new CommandResult(output, Now(), ok, false, sw.Elapsed.TotalMilliseconds);
        }
        catch (Exception ex)
        {
            log.LogWarning("command widget failed: {Msg}", ex.Message);
            return new CommandResult(ex.Message, Now(), false, false, sw.Elapsed.TotalMilliseconds);
        }
    }

    /// <summary>The end of <paramref name="output"/>: what a run printed last is what a live view is read for.</summary>
    internal static string TailOutput(string output, int maxChars = MaxOutput)
    {
        if (output.Length <= maxChars) return output;
        var start = output.Length - maxChars;
        if (char.IsLowSurrogate(output[start])) start++;
        return "…" + output[start..];
    }

    internal static string TruncateOutput(string output, int maxChars = MaxOutput)
    {
        if (output.Length <= maxChars) return output;
        var cut = maxChars > 0 && char.IsHighSurrogate(output[maxChars - 1]) ? maxChars - 1 : maxChars;
        return output[..cut] + "…";
    }

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    /// <summary>Collects a stream's bytes (up to a cap, the rest is drained and dropped) and can be read at any time.</summary>
    private sealed class Capture
    {
        private const int Cap = 64 * 1024;
        private readonly MemoryStream _buf = new();
        // the last bytes read, whatever came before: the live view of a run that prints more than Cap
        private const int TailCap = 32 * 1024;
        private readonly byte[] _tail = new byte[TailCap];
        private long _total;

        public async Task Pump(Stream s)
        {
            var chunk = new byte[8192];
            try
            {
                int n;
                while ((n = await s.ReadAsync(chunk)) > 0)
                    lock (_buf)
                    {
                        if (_buf.Length < Cap) _buf.Write(chunk, 0, (int)Math.Min(n, Cap - _buf.Length));
                        for (var i = 0; i < n; i++) _tail[(int)((_total + i) % TailCap)] = chunk[i];
                        _total += n;
                    }
            }
            catch (Exception) { /* the process object was disposed while a background process still held the pipe */ }
        }

        /// <summary>The last <see cref="TailCap"/> bytes read so far, starting at a whole character.</summary>
        public string Tail()
        {
            lock (_buf)
            {
                var len = (int)Math.Min(_total, TailCap);
                var bytes = new byte[len];
                var from = _total - len;
                for (var i = 0; i < len; i++) bytes[i] = _tail[(int)((from + i) % TailCap)];
                var skip = 0;
                if (_total > TailCap) while (skip < len && skip < 4 && (bytes[skip] & 0xC0) == 0x80) skip++; // cut inside a character
                var end = TrimIncompleteUtf8Tail(bytes.AsSpan(skip, len - skip));
                return Encoding.UTF8.GetString(bytes, skip, end);
            }
        }

        public string Text()
        {
            lock (_buf)
            {
                var bytes = _buf.GetBuffer();
                var len = (int)_buf.Length;
                if (len == Cap) len = TrimIncompleteUtf8Tail(bytes.AsSpan(0, len));
                return Encoding.UTF8.GetString(bytes, 0, len);
            }
        }

        private static int TrimIncompleteUtf8Tail(ReadOnlySpan<byte> span)
        {
            var cont = 0;
            while (cont < 3 && cont < span.Length && (span[span.Length - 1 - cont] & 0xC0) == 0x80) cont++;
            if (cont >= span.Length) return span.Length;
            var leadIdx = span.Length - 1 - cont;
            var lead = span[leadIdx];
            if (lead < 0x80) return span.Length;
            var needed = (lead & 0xE0) == 0xC0 ? 2 : (lead & 0xF0) == 0xE0 ? 3 : (lead & 0xF8) == 0xF0 ? 4 : 1;
            return cont + 1 < needed ? leadIdx : span.Length;
        }
    }
}
