using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace PhoneBox.Agent;

/// <summary>What the phone gets back from the terminal: text printed from <c>Next - Text.Length</c> on, and whether a shell is alive.</summary>
public sealed record TerminalOutput(string Text, long Next, bool Alive);

/// <summary>
/// The Terminal widget: a shell on this computer that the phone types lines into. It is the one thing in PhoneBox that
/// runs what the phone typed rather than what Settings holds, so it is off until the widget is given a PIN, the PIN is
/// asked for on the phone every time, a few wrong ones lock it for a while, the session closes by itself when idle, and
/// every line lands in the action history.
/// </summary>
public sealed class TerminalSessions(ConfigStore cfg, ILogger<TerminalSessions> log) : IDisposable
{
    internal const int MinPin = 4, MaxPin = 12, MaxFailures = 5, MaxLine = 2000, BufferCap = 64 * 1024;
    internal static readonly TimeSpan LockFor = TimeSpan.FromMinutes(10);
    internal const int DefaultIdleMin = 5, MaxIdleMin = 120;

    /// <summary>The clock, replaceable by tests (milliseconds).</summary>
    internal Func<long> Now { get; init; } = () => Environment.TickCount64;

    private readonly ConcurrentDictionary<string, Session> _sessions = new();
    private readonly ConcurrentDictionary<string, Guard> _guards = new();

    private System.Threading.Timer? _sweep;

    private sealed class Guard { public int Failures; public long LockedUntil; }

    private sealed class Session(string token, string name)
    {
        public readonly string Token = token, Name = name;
        public long LastUsed;
        public Process? Shell;
        public readonly StringBuilder Buffer = new();
        public long Total; // characters ever written; Buffer holds the last BufferCap of them
        public readonly object Gate = new();

        public void Write(string text)
        {
            lock (Gate)
            {
                Buffer.Append(text);
                Total += text.Length;
                if (Buffer.Length > BufferCap) Buffer.Remove(0, Buffer.Length - BufferCap);
            }
        }
    }

    private WidgetConfig? Find(string pageId, string widgetId) =>
        cfg.Get().Pages.FirstOrDefault(p => p.Enabled && p.Id == pageId)?.Widgets?.FirstOrDefault(x => x.Id == widgetId && x.Type == "terminal");

    /// <summary>The widget's PIN when it is one the terminal accepts (digits only, long enough), or null: the terminal is off.</summary>
    internal static string? Pin(WidgetConfig w) =>
        w.Str("pin")?.Trim() is { Length: >= MinPin and <= MaxPin } pin && pin.All(char.IsAsciiDigit) ? pin : null;

    private static string Key(string pageId, string widgetId) => pageId + "/" + widgetId;

    /// <summary>Seconds until the PIN may be tried again, or 0.</summary>
    public int LockedSeconds(string pageId, string widgetId) =>
        _guards.TryGetValue(Key(pageId, widgetId), out var g) && g.LockedUntil > Now() ? (int)Math.Ceiling((g.LockedUntil - Now()) / 1000.0) : 0;

    /// <summary>
    /// Opens a session with the PIN typed on the phone. Returns its token, or null with why: "off" (no such widget or no
    /// PIN set), "locked" (too many wrong PINs; nothing is tried meanwhile, not even the right one) or "pin".
    /// </summary>
    public (string? Token, string? Error, int LockedSeconds) Open(string pageId, string widgetId, string? pin)
    {
        if (Find(pageId, widgetId) is not { } w || Pin(w) is not { } expected) return (null, "off", 0);
        var key = Key(pageId, widgetId);
        var name = w.Str("title") is { Length: > 0 } title ? title : "Terminal";
        var guard = _guards.GetOrAdd(key, _ => new Guard());
        lock (guard)
        {
            if (guard.LockedUntil > Now()) return (null, "locked", LockedSeconds(pageId, widgetId));
            // compared as hashes in constant time: how long a wrong PIN takes says nothing about the right one
            var same = CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(pin ?? "")), SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
            if (!same)
            {
                guard.Failures++;
                var locked = guard.Failures >= MaxFailures;
                if (locked) { guard.LockedUntil = Now() + (long)LockFor.TotalMilliseconds; guard.Failures = 0; }
                ActionLog.Add("terminal", name, locked ? "wrong PIN: locked for 10 minutes" : "wrong PIN", ok: false);
                log.LogWarning("terminal {Key}: wrong PIN{Locked}", key, locked ? ", locked" : "");
                return (null, locked ? "locked" : "pin", locked ? (int)LockFor.TotalSeconds : 0);
            }
            guard.Failures = 0;
        }
        Close(pageId, widgetId);
        // from the first session on, idle ones are ended even when no phone asks any more
        lock (_guards) _sweep ??= new System.Threading.Timer(_ => Sweep(), null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
        var session = new Session(Convert.ToHexString(RandomNumberGenerator.GetBytes(24)), name) { LastUsed = Now() };
        _sessions[key] = session;
        ActionLog.Add("terminal", name, "opened from the phone");
        return (session.Token, null, 0);
    }

    // The session for this token, if it is still the widget's and has not sat idle past its limit.
    private Session? Use(string pageId, string widgetId, string? token)
    {
        var key = Key(pageId, widgetId);
        if (!_sessions.TryGetValue(key, out var s)) return null;
        var w = Find(pageId, widgetId);
        var idle = TimeSpan.FromMinutes(Math.Clamp(w?.Int("idle") ?? DefaultIdleMin, 1, MaxIdleMin));
        // a widget that lost its PIN, was removed or hidden, or sat idle: the session is over whoever asks
        if (w is null || Pin(w) is null || Now() - s.LastUsed > idle.TotalMilliseconds) { End(key, s, "closed: idle"); return null; }
        if (token is null || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(token), Encoding.ASCII.GetBytes(s.Token))) return null;
        return s;
    }

    /// <summary>Types one line into the session's shell (starting the shell if none is alive). False when the session is gone.</summary>
    public bool Exec(string pageId, string widgetId, string? token, string? line)
    {
        if (Use(pageId, widgetId, token) is not { } s) return false;
        line = (line ?? "").TrimEnd('\r', '\n');
        if (line.Length > MaxLine || line.Any(c => char.IsControl(c) && c != '\t')) return false;
        s.LastUsed = Now();
        ActionLog.Add("terminal", s.Name, line.Length == 0 ? "(empty line)" : line);
        lock (s.Gate)
        {
            if (s.Shell is null || s.Shell.HasExited) s.Shell = Start(s);
            if (s.Shell is null) return true; // the failure is in the output
        }
        s.Write("> " + line + "\n");
        try
        {
            s.Shell.StandardInput.Write(line + "\n");
            s.Shell.StandardInput.Flush();
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or ObjectDisposedException) { s.Write("(the shell has ended)\n"); }
        return true;
    }

    /// <summary>What the shell printed from <paramref name="since"/> on. Null when the session is gone. Reading does not keep an idle session open.</summary>
    public TerminalOutput? Read(string pageId, string widgetId, string? token, long since)
    {
        if (Use(pageId, widgetId, token) is not { } s) return null;
        lock (s.Gate)
        {
            var start = s.Total - s.Buffer.Length;
            var from = (int)(Math.Clamp(since, start, s.Total) - start);
            return new TerminalOutput(s.Buffer.ToString(from, s.Buffer.Length - from), s.Total, s.Shell is { HasExited: false });
        }
    }

    /// <summary>Ends what is running by ending the shell (the next line starts a new one, in the home folder again).</summary>
    public bool Stop(string pageId, string widgetId, string? token)
    {
        if (Use(pageId, widgetId, token) is not { } s) return false;
        s.LastUsed = Now();
        Kill(s);
        s.Write("— stopped\n");
        ActionLog.Add("terminal", s.Name, "stopped from the phone", ok: false);
        return true;
    }

    /// <summary>Closes the widget's session, whoever holds it (the phone's Lock button, a new session, or Settings).</summary>
    public void Close(string pageId, string widgetId)
    {
        var key = Key(pageId, widgetId);
        if (_sessions.TryGetValue(key, out var s)) End(key, s, "closed");
    }

    /// <summary>The same, but only for the session's own holder (the phone's Lock button).</summary>
    public bool Close(string pageId, string widgetId, string? token)
    {
        if (Use(pageId, widgetId, token) is not { } s) return false;
        End(Key(pageId, widgetId), s, "closed from the phone");
        return true;
    }

    /// <summary>Ends sessions that sat idle, so a shell is not left running because the phone stopped asking.</summary>
    public void Sweep()
    {
        foreach (var (key, _) in _sessions)
        {
            var slash = key.IndexOf('/');
            Use(key[..slash], key[(slash + 1)..], null);
        }
    }

    private void End(string key, Session s, string why)
    {
        if (!_sessions.TryRemove(new KeyValuePair<string, Session>(key, s))) return;
        Kill(s);
        ActionLog.Add("terminal", s.Name, why);
    }

    private static void Kill(Session s)
    {
        Process? shell;
        lock (s.Gate) { shell = s.Shell; s.Shell = null; }
        if (shell is null) return;
        try { if (!shell.HasExited) shell.Kill(entireProcessTree: true); } catch { /* it ended by itself just now */ }
        shell.Dispose();
    }

    private Process? Start(Session s)
    {
        try
        {
            var windows = OperatingSystem.IsWindows();
            var shell = windows ? "powershell.exe" : OperatingSystem.IsMacOS() ? "/bin/zsh" : File.Exists("/bin/bash") ? "/bin/bash" : "/bin/sh";
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var psi = new ProcessStartInfo(shell)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false),
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                WorkingDirectory = Directory.Exists(home) ? home : AppPaths.NeutralCwd,
            };
            // "-Command -" reads the lines from standard input and keeps variables and the folder between them
            string[] args = windows ? ["-NoLogo", "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-Command", "-"] : ["-l"];
            foreach (var a in args) psi.ArgumentList.Add(a);
            var p = Process.Start(psi)!;
            _ = Pump(p.StandardOutput, s);
            _ = Pump(p.StandardError, s);
            if (windows) p.StandardInput.Write("[Console]::OutputEncoding=[Text.Encoding]::UTF8; $ProgressPreference='SilentlyContinue'\n");
            return p;
        }
        catch (Exception ex)
        {
            log.LogWarning("terminal: the shell did not start: {Msg}", ex.Message);
            s.Write("(the shell did not start: " + ex.Message + ")\n");
            return null;
        }
    }

    private static async Task Pump(StreamReader reader, Session s)
    {
        var chunk = new char[4096];
        try
        {
            int n;
            while ((n = await reader.ReadAsync(chunk)) > 0) s.Write(new string(chunk, 0, n).Replace("\r\n", "\n"));
        }
        catch (Exception) { /* the shell was ended while it was being read */ }
    }

    public void Dispose()
    {
        _sweep?.Dispose();
        foreach (var (key, s) in _sessions) { _sessions.TryRemove(key, out _); Kill(s); }
    }
}
