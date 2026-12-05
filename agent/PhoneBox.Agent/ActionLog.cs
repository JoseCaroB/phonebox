using System.Text.Json;

namespace PhoneBox.Agent;

/// <param name="At">When, in epoch milliseconds.</param>
/// <param name="Kind">"command" (a command widget run from the phone), "kill" (a process ended), "approval" (a coding
/// agent's prompt answered) or "shortcut" (a key pressed on the phone).</param>
/// <param name="What">The widget's title, the process, the prompt's tool and project, or the shortcut's label.</param>
/// <param name="Detail">The outcome or the answer.</param>
public sealed record ActionEntry(long At, string Kind, string What, string Detail, bool Ok);

/// <summary>
/// What the phone made this computer do: the last <see cref="Max"/> actions, shown in Settings › Action history. Kept
/// in memory, and in <c>actions.json</c> beside config.json (owner-only) once <see cref="Open"/> names the file, so the
/// list survives a restart. Never sent to a phone: /api/actions is not on the USB or Wi-Fi allow-lists.
/// </summary>
public static class ActionLog
{
    public const int Max = ActionLogStore.Max;
    private static readonly ActionLogStore Shared = new();

    /// <summary>Loads the saved list and saves every later action to <paramref name="path"/>.</summary>
    public static void Open(string path) => Shared.Open(path);
    public static void Add(string kind, string what, string detail, bool ok = true) => Shared.Add(kind, what, detail, ok);
    /// <summary>The newest action first.</summary>
    public static IReadOnlyList<ActionEntry> Snapshot() => Shared.Snapshot();
    public static void Clear() => Shared.Clear();
}

/// <summary>The list behind <see cref="ActionLog"/>; tests make their own.</summary>
internal sealed class ActionLogStore
{
    public const int Max = 300;
    private const int MaxText = 300;
    private readonly object _gate = new();
    private readonly LinkedList<ActionEntry> _entries = new();
    private string? _path;

    public void Open(string path)
    {
        lock (_gate)
        {
            _path = path;
            _entries.Clear();
            try
            {
                if (!File.Exists(path)) return;
                var saved = JsonSerializer.Deserialize<List<ActionEntry>>(File.ReadAllText(path), JsonSerializerOptions.Web) ?? [];
                foreach (var e in saved.Where(e => e is { Kind: not null, What: not null }).TakeLast(Max)) _entries.AddLast(e);
            }
            catch (Exception) { /* a damaged history is not worth stopping the agent for: it starts empty */ }
        }
    }

    public void Add(string kind, string what, string detail, bool ok = true)
    {
        var entry = new ActionEntry(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), kind, Cut(what), Cut(detail), ok);
        lock (_gate)
        {
            // a key pressed again and again (volume up) is one line with the time of the last press
            if (kind == "shortcut" && _entries.Last?.Value is { Kind: "shortcut" } last && last.What == entry.What && last.Detail == entry.Detail && last.Ok == ok)
                _entries.RemoveLast();
            _entries.AddLast(entry);
            while (_entries.Count > Max) _entries.RemoveFirst();
            Save();
        }
    }

    public IReadOnlyList<ActionEntry> Snapshot()
    {
        lock (_gate) return _entries.Reverse().ToList();
    }

    public void Clear()
    {
        lock (_gate) { _entries.Clear(); Save(); }
    }

    private void Save()
    {
        if (_path is null) return;
        try { AppPaths.WriteAllTextPrivate(_path, JsonSerializer.Serialize(_entries, JsonSerializerOptions.Web)); }
        catch (Exception) { /* the list in memory still answers the settings page */ }
    }

    private static string Cut(string? s)
    {
        s = (s ?? "").ReplaceLineEndings(" ").Trim();
        if (s.Length <= MaxText) return s;
        var cut = char.IsHighSurrogate(s[MaxText - 1]) ? MaxText - 1 : MaxText;
        return s[..cut] + "…";
    }
}
