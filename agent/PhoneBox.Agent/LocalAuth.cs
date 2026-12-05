using System.Security.Cryptography;
using System.Text;

namespace PhoneBox.Agent;

/// <summary>
/// A password for the local port (127.0.0.1:8765). Upstream PhoneBox lets every program on the computer use that port,
/// which on a computer with several accounts, under WSL with mirrored networking or with a container on the host network
/// lets someone else add a command widget, read the stored keys or answer a coding agent's permission prompt.
/// <list type="bullet">
/// <item>The key: 32 random bytes in <c>local-key.txt</c> next to the settings, readable by this account only (0600 on
/// macOS/Linux, the profile's ACL on Windows). Scripts send it as <c>X-PhoneBox-Local-Key</c>.</item>
/// <item>The settings page: the tray (or a second launch of the agent) opens <c>/login?c=…</c> with a one-time code that
/// works once, for one minute. The answer sets an HttpOnly, SameSite=Strict cookie derived from the key, so the key itself
/// never reaches the browser, its history or a log.</item>
/// <item>A few paths stay open: the login page, the favicon, a minimal <c>/api/info</c> for the installer, and the
/// webhooks with their own key.</item>
/// <item>The coding agents' hooks (<c>/api/hooks/*</c>) take a key of their own in <c>?k=</c>, derived from the local
/// key: it sits in the agents' settings files (~/.claude/settings.json…), which people sync and share, and it opens
/// nothing but the hooks. Without it any program could put made-up permission cards on the phone.</item>
/// </list>
/// Deleting <c>local-key.txt</c> and restarting the agent makes a new key and signs every browser out.
/// </summary>
public sealed class LocalAuth
{
    public const string HeaderName = "X-PhoneBox-Local-Key";
    public const string CookieName = "pbx_local";
    public const string FileName = "local-key.txt";
    public const long CodeLifetimeMs = 60_000;
    private const int MaxCodes = 8;

    private readonly byte[] _key;
    private readonly byte[] _cookie;
    private readonly Lock _lock = new();
    private readonly Dictionary<string, long> _codes = new(StringComparer.Ordinal); // one-time code -> expires at

    public LocalAuth(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32) throw new ArgumentException("the local key is too short", nameof(key));
        Key = key;
        _key = Encoding.UTF8.GetBytes(key);
        _cookie = Encoding.ASCII.GetBytes(CookieValue);
    }

    /// <summary>The key itself (scripts on this computer read it from the file).</summary>
    public string Key { get; }

    /// <summary>The cookie's value: an HMAC of the key, so a cookie that leaks is not the key and a new key ends it.</summary>
    public string CookieValue => Base64Url(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Key), "phonebox-settings-cookie-v1"u8));

    /// <summary>The key the coding agents' hooks send: an HMAC of the local key, good for <c>/api/hooks/*</c> only.</summary>
    public string HookKey => Base64Url(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Key), "phonebox-hook-key-v1"u8));

    /// <summary>
    /// What the installed hooks add to their address: <c>?k=&lt;hook key&gt;</c> for the running agent, set once at startup.
    /// Empty in tests that build hook commands without an agent.
    /// </summary>
    public static string HookQuery { get; set; } = "";

    /// <summary>The hook's address for a shell command: quoted when it carries the key (a bare ? is a glob in zsh).</summary>
    public static string HookUrl(int port, string endpoint) =>
        HookQuery.Length == 0 ? $"http://127.0.0.1:{port}{endpoint}" : $"\"http://127.0.0.1:{port}{endpoint}{HookQuery}\"";

    /// <summary>True when a hook's request carries the hook key in <c>?k=</c>.</summary>
    public bool HookAuthorized(string? given) => Same(given, Encoding.UTF8.GetBytes(HookKey));

    /// <summary>Where the key is kept for the default settings (an agent started with --config keeps it beside that file).</summary>
    public static string DefaultPath => Path.Combine(AppPaths.ConfigDir, FileName);

    /// <summary>Reads the key file, creating it (owner only) when it is missing, empty or malformed.</summary>
    public static LocalAuth LoadOrCreate(string? path = null)
    {
        path ??= DefaultPath;
        if (ReadKey(path) is { } existing)
        {
            AppPaths.RestrictToOwner(path);
            return new LocalAuth(existing);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var key = Base64Url(RandomNumberGenerator.GetBytes(32));
        AppPaths.WriteAllTextPrivate(path, key + "\n");
        return new LocalAuth(key);
    }

    /// <summary>The key in the file, or null when there is no usable one.</summary>
    public static string? ReadKey(string? path = null)
    {
        try
        {
            var text = File.ReadAllText(path ?? DefaultPath).Trim();
            return text.Length is >= 32 and <= 256 && text.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_') ? text : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>True when the request carries the key (a script) or the settings page's cookie (a signed-in browser).</summary>
    public bool Authorized(IHeaderDictionary headers, IRequestCookieCollection cookies)
    {
        if (headers.TryGetValue(HeaderName, out var given) && Same(given.ToString(), _key)) return true;
        return cookies.TryGetValue(CookieName, out var cookie) && Same(cookie, _cookie);
    }

    private static bool Same(string? given, byte[] expected) =>
        !string.IsNullOrEmpty(given) && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), expected);

    /// <summary>A new one-time login code (the tray and a second launch put it in the address they open).</summary>
    public string IssueCode(long? nowMs = null)
    {
        var now = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var code = Base64Url(RandomNumberGenerator.GetBytes(24));
        lock (_lock)
        {
            foreach (var old in _codes.Where(c => c.Value < now).Select(c => c.Key).ToList()) _codes.Remove(old);
            // a handful at most: a program that keeps asking (it has the key anyway) cannot fill the memory
            while (_codes.Count >= MaxCodes) _codes.Remove(_codes.MinBy(c => c.Value).Key);
            _codes[code] = now + CodeLifetimeMs;
        }
        return code;
    }

    /// <summary>True once for a code that was issued and has not expired; the code stops working either way.</summary>
    public bool RedeemCode(string? code, long? nowMs = null)
    {
        if (string.IsNullOrEmpty(code) || code.Length > 64) return false;
        var now = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        lock (_lock)
        {
            string? match = null;
            foreach (var known in _codes.Keys)
                if (CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(known), Encoding.UTF8.GetBytes(code))) match = known;
            if (match is null) return false;
            var expires = _codes[match];
            _codes.Remove(match);
            return now <= expires;
        }
    }

    /// <summary>The address that signs the browser in and shows the settings: <c>http://127.0.0.1:port/login?c=…</c>.</summary>
    public string LoginUrl(string settingsUrl) => settingsUrl.TrimEnd('/') + "/login?c=" + IssueCode();

    /// <summary>Sets the settings page's cookie (30 days, this site only, never readable by scripts).</summary>
    public void SignIn(HttpResponse res) =>
        res.Cookies.Append(CookieName, CookieValue, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            MaxAge = TimeSpan.FromDays(30),
            IsEssential = true,
        });

    /// <summary>
    /// For a second launch of the agent: asks the running one for a login address with the key from the file, or returns
    /// the plain settings address (which shows how to sign in) when that is not possible.
    /// </summary>
    public static string LoginUrlFromRunningAgent(string settingsUrl, string? keyPath = null)
    {
        if (ReadKey(keyPath) is not { } key) return settingsUrl;
        try
        {
            using var http = new HttpClient(new SocketsHttpHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(5) };
            using var req = new HttpRequestMessage(HttpMethod.Post, settingsUrl.TrimEnd('/') + "/api/local/login-code");
            req.Headers.Add(HeaderName, key);
            using var res = http.Send(req);
            if (!res.IsSuccessStatusCode) return settingsUrl;
            using var reader = new StreamReader(res.Content.ReadAsStream());
            var code = reader.ReadToEnd().Trim();
            return code.Length is > 0 and <= 64 && code.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
                ? settingsUrl.TrimEnd('/') + "/login?c=" + code
                : settingsUrl;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException) { return settingsUrl; }
    }

    /// <summary>
    /// Local paths that work without the key. Each is either harmless or checks a key of its own:
    /// the login page and favicon and the installer's liveness check. The webhooks and the coding agents' hooks are
    /// checked by the gate against their own keys (see <see cref="IsHookPath"/>).
    /// </summary>
    public static bool IsOpenPath(string method, PathString path) =>
        HttpMethods.IsGet(method) && (path == "/login" || path == "/favicon.ico" || path == "/api/info");

    /// <summary>A coding agent's hook: POST /api/hooks/…, opened by the hook key.</summary>
    public static bool IsHookPath(string method, PathString path) =>
        HttpMethods.IsPost(method) && path.StartsWithSegments("/api/hooks");

    /// <summary>The page for a browser without the cookie: how to open the settings signed in.</summary>
    public const string SignInPage = """
        <!doctype html><html lang="en"><head><meta charset="utf-8"><title>PhoneBox</title>
        <meta name="viewport" content="width=device-width,initial-scale=1">
        <style>body{font:16px system-ui,sans-serif;max-width:36rem;margin:12vh auto;padding:0 1.5rem;color:#222}
        @media(prefers-color-scheme:dark){body{background:#111;color:#ddd}}code{font-size:.95em}</style></head><body>
        <h1>PhoneBox settings are locked</h1>
        <p>Open them from the PhoneBox icon in the taskbar tray (<b>Settings</b>, or double-click the icon), or start
        PhoneBox again: it opens this page signed in.</p>
        <p lang="es">Abre los ajustes desde el icono de PhoneBox en la bandeja del sistema (<b>Settings</b> o doble clic),
        o vuelve a abrir PhoneBox: abrirá esta página con la sesión iniciada.</p>
        <p><small>A sign-in link works once, for one minute. Scripts can send the key from <code>local-key.txt</code>
        (next to <code>config.json</code>) in the <code>X-PhoneBox-Local-Key</code> header.</small></p>
        </body></html>
        """;

    private static string Base64Url(ReadOnlySpan<byte> bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
