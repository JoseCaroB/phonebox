using System.Text.Json;
using System.Text.RegularExpressions;

namespace PhoneBox.Agent;

/// <summary>
/// Which permission prompts the phone asks a second tap for. Upstream marks every tool that is not read-only, so nearly
/// every card is "high risk" and the second tap becomes a habit. Here the mark is kept for what is hard to undo or
/// reaches outside the project:
/// <list type="bullet">
/// <item>a command that deletes, rewrites history, publishes, changes the system, runs downloaded code, runs as
/// another user, reaches another machine or touches keys and system folders, and one too long to read on a phone;</item>
/// <item>a file written outside the project folder, or one of the project's sensitive files (.env, .git, CI workflows);</item>
/// <item>every tool that is neither read-only, a shell nor a file edit (MCP tools, sub-agents, anything new): unknown
/// means high risk, as before.</item>
/// </list>
/// A pattern list cannot recognise every dangerous command: the card always shows the whole command, and
/// <c>claude.doubleTapAllWrites</c> in config.json brings back the second tap for every write.
/// </summary>
internal static partial class RiskRules
{
    /// <summary>A command longer than this is not read on a phone before it is allowed.</summary>
    internal const int LongCommand = 1500;

    internal static bool IsHighRisk(string tool, JsonElement input, string cwd)
    {
        if (!ClaudeHook.IsHighRisk(tool)) return false; // read-only tools
        if (input.ValueKind != JsonValueKind.Object) return true;
        switch (tool)
        {
            case "Bash" or "PowerShell" or "bash" or "shell":
                return Str(input, "command") is not { } command || DangerousCommand(command);
            case "Edit" or "MultiEdit" or "Write" or "NotebookEdit":
                return (Str(input, "file_path") ?? Str(input, "notebook_path") ?? Str(input, "path")) is not { } file
                    || SensitiveFile(file, cwd);
            default:
                return true;
        }
    }

    internal static bool DangerousCommand(string command) =>
        string.IsNullOrWhiteSpace(command) || command.Length > LongCommand || Dangerous().IsMatch(command);

    /// <summary>True for a file outside <paramref name="cwd"/> (or when that cannot be told) and for the project's own sensitive files.</summary>
    internal static bool SensitiveFile(string file, string cwd)
    {
        var path = file.Trim().Replace('\\', '/');
        if (path.Length == 0 || path.StartsWith('~') || path.Contains('$') || path.Contains('%')) return true;
        if (path.Split('/').Any(part => part == "..")) return true;
        var rooted = path.StartsWith('/') || (path.Length >= 2 && char.IsAsciiLetter(path[0]) && path[1] == ':');
        if (rooted)
        {
            var root = cwd.Trim().Replace('\\', '/').TrimEnd('/');
            if (root.Length == 0 || !path.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase)) return true;
            path = path[(root.Length + 1)..];
        }
        return SensitivePath().IsMatch("/" + path);
    }

    private static string? Str(JsonElement o, string name) =>
        o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    // (?<![\w-]) rather than \b in front: "--no-rm" and "farm" are not rm
    [GeneratedRegex("""
        (?<![\w.-])(
          rm\s+(-\w*[rRf]|--recursive|--force|--no-preserve-root)
        | (rmdir|rd)\s+/s | del\s[^|;&]*/[sqf]\b | erase\s
        | (Remove-Item|ri)\s[^|;]*-(r|rec|recurse|fo|force)\b | Clear-(Content|Item|RecycleBin)\b
        | find\s[^|;&]*\s-(delete|exec\s+rm) | xargs\s+(-\S+\s+)*rm\b | shred\b | truncate\s
        | git\s+(-\S+\s+)*(push|clean|rebase|filter-branch|filter-repo|gc\s+--prune|update-ref\s+-d)\b
        | git\s+(-\S+\s+)*(reset\s+--hard|checkout\s+(--\s|\.)|restore\s|branch\s+-D|stash\s+(drop|clear)|tag\s+-d|remote\s+(add|set-url))
        | gh\s+(repo\s+(delete|create|edit|archive)|pr\s+(merge|close)|release\s+(create|delete)|secret\s|api\s[^|;&]*(-X|--method)\s*(POST|PUT|PATCH|DELETE))
        | sudo\b | doas\b | su\s+-?\w | runas\b | Start-Process\s[^|;]*-Verb\s+RunAs
        | shutdown\b | reboot\b | poweroff\b | halt\b | (Stop|Restart)-Computer\b | logoff\b
        | mkfs\S*\b | fdisk\b | parted\b | diskpart\b | format(\.com)?\s+\w: | Format-Volume\b | Clear-Disk\b | dd\s[^|;&]*\bof=
        | (chmod|chown|chgrp|icacls|takeown)\s[^|;&]*(-R\b|/[tT]\b|--recursive)
        | (kill|pkill|killall|taskkill|Stop-Process|spps)\b
        | reg(\.exe)?\s+(add|delete|import)\b | (New|Set|Remove)-ItemProperty\b | Set-ExecutionPolicy\b
        | bcdedit\b | schtasks\b | sc(\.exe)?\s+(create|delete|config|stop)\b | (New|Remove|Stop|Set)-Service\b | systemctl\s+(stop|disable|mask|enable|restart)\b
        | crontab\b | launchctl\b | netsh\b | iptables\b | ufw\b | (New|Remove|Set)-NetFirewallRule\b
        | (iex|Invoke-Expression)\b | eval\s
        | (npm|pnpm|yarn|cargo|gem|twine|poetry)\s+(-\S+\s+)*(publish|unpublish|upload|yank|login|adduser)\b | dotnet\s+nuget\s+(push|delete)\b
        | docker\s+(-\S+\s+)*((system|volume|image|container|network|builder)\s+(prune|rm)|rm|rmi|push|login)\b | docker\s+compose\s+down\b
        | kubectl\s+(-\S+\s+)*(delete|apply|drain|scale|rollout)\b | helm\s+(install|upgrade|uninstall|delete)\b
        | terraform\s+(apply|destroy|import|state)\b | pulumi\s+(up|destroy)\b
        | (ssh|scp|sftp|rsync|ftp|telnet|nc|ncat|netcat)\b
        | (aws|gcloud|az|doctl|heroku|vercel|netlify|fly|flyctl|wrangler|firebase)\s
        | (psql|mysql|sqlcmd|mongosh?|redis-cli|sqlite3)\b
        | (apt|apt-get|dnf|yum|pacman|brew|choco|winget|scoop)\s+(-\S+\s+)*(install|remove|uninstall|purge|upgrade)\b
        | (pip|pip3|npm|pnpm|yarn)\s+(-\S+\s+)*(install|i|add|uninstall|remove)\s+(-g\b|--global\b|--user\b)
        )
        | \|\s*(sudo\s+)?(sh|bash|zsh|fish|pwsh|powershell|python\d?|node|perl|ruby|iex|Invoke-Expression)\b
        | \b(drop|truncate)\s+(table|database|schema|index)\b | \bdelete\s+from\b
        | :\(\)\s*\{ | >\s*/dev/(sd|nvme|disk|hd) | --no-verify\b | --force\b | --hard\b
        | (^|[\s"'=:/\\])(\.ssh|\.gnupg|\.aws|\.kube|\.docker|\.npmrc|\.netrc|\.pypirc|\.git-credentials|\.env(\.\w+)?|id_(rsa|ed25519|ecdsa)|local-key\.txt)([\s"'/\\]|$)
        | (^|[\s"'=])(/etc|/boot|/usr|/bin|/sbin|/var|/sys|/proc|/Library|/System)/
        | [A-Za-z]:[\\/](Windows|Program\ Files|ProgramData)\b | \\AppData\\ | /AppData/ | \bHK(LM|CU|CR|U)\b | \bHKEY_
        | (^|[\s"'=;&|(])(~|\$HOME|\$env:(USERPROFILE|APPDATA|LOCALAPPDATA)|%(USERPROFILE|APPDATA|LOCALAPPDATA)%)([\\/]|\s|$)
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex Dangerous();

    [GeneratedRegex("""/(\.git|\.github|\.ssh|\.aws|\.gnupg|\.husky|\.vscode|\.claude|\.cursor|\.codex)(/|$)|/(\.env(\.[\w-]+)?|\.npmrc|\.netrc|\.pypirc|\.git-credentials|\.gitconfig|\.bashrc|\.zshrc|\.profile|id_(rsa|ed25519|ecdsa)[^/]*|[^/]*\.(pem|key|pfx|p12|jks|keystore))$""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex SensitivePath();
}
