using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PhoneBox.Agent;
using Xunit;

/// <summary>The local port's password (LocalAuth): the key file, the one-time codes and the gate in front of real endpoints.</summary>
public sealed class LocalAuthTests : IAsyncLifetime
{
    private const string WebhookKey = "hook-key-0123456789abcdef0123456789abcdef";
    private const string WifiKey = "wifi-key-0123456789abcdef0123456789abcdef";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "pb-local-auth-" + Guid.NewGuid());
    private readonly LocalAuth _auth;
    private readonly ConfigStore _store;
    private WebApplication? _app;
    private HttpClient? _http;
    private int _local;
    private int _commandRuns;

    public LocalAuthTests()
    {
        Directory.CreateDirectory(_root);
        _auth = LocalAuth.LoadOrCreate(Path.Combine(_root, LocalAuth.FileName));
        var config = Path.Combine(_root, "config.json");
        File.WriteAllText(config, "{\"lan\":{\"enabled\":false,\"token\":\"" + WifiKey + "\",\"webhookToken\":\"" + WebhookKey + "\"}}");
        _store = new ConfigStore(config);
    }

    public async Task InitializeAsync()
    {
        for (var attempt = 0; ; attempt++)
        {
            _local = UsbLink.FreeLoopbackPort();
            try { _app = await StartAsync(); break; }
            catch (IOException) when (attempt < 5) { }
        }
        // no cookie jar and no redirects: every test says exactly what it sends
        _http = new HttpClient(new SocketsHttpHandler { UseProxy = false, UseCookies = false, AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(20) };
    }

    private async Task<WebApplication> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, _local));
        var app = builder.Build();
        var usb = new UsbLink(UsbLink.FreeLoopbackPort(), "pin");
        var gate = new RequestGate(_local, [$"http://127.0.0.1:{_local}", $"http://localhost:{_local}"], usb, null, _store,
            _ => false, NullLogger.Instance, _auth);
        app.UseRouting();
        app.Use(gate.InvokeAsync);
        app.MapGet("/", () => Results.Content("settings page", "text/html"));
        app.MapGet("/api/settings", () => Results.Text("secrets"));
        app.MapGet("/api/widget/{page}/{widget}", () => { Interlocked.Increment(ref _commandRuns); return Results.Ok(); });
        app.MapPost("/api/hooks/claude/permission", () => Results.Ok());
        app.MapPost("/api/approvals/{id}", () => Results.Ok());
        app.MapPost("/api/push", () => Results.Ok());
        app.MapGet("/api/info", () => Results.Json(new { version = "x", configPath = "C:/secret/path" }));
        app.MapGet("/login", (string? c, HttpResponse res) =>
        {
            if (!_auth.RedeemCode(c)) return Results.StatusCode(401);
            _auth.SignIn(res);
            return Results.Redirect("/");
        });
        await app.StartAsync();
        return app;
    }

    public async Task DisposeAsync()
    {
        _http?.Dispose();
        if (_app is not null) { await _app.StopAsync(); await _app.DisposeAsync(); }
        try { Directory.Delete(_root, true); } catch (IOException) { }
    }

    private string Url(string path) => $"http://127.0.0.1:{_local}{path}";

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, Action<HttpRequestMessage>? with = null)
    {
        var m = new HttpRequestMessage(method, Url(path));
        with?.Invoke(m);
        return await _http!.SendAsync(m);
    }

    // ---- the key file ----

    [Fact]
    public void TheKeyIsKeptAndReused()
    {
        var path = Path.Combine(_root, LocalAuth.FileName);
        Assert.Equal(_auth.Key, LocalAuth.LoadOrCreate(path).Key);
        Assert.True(_auth.Key.Length >= 43);
        if (!OperatingSystem.IsWindows())
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path));
    }

    [Fact]
    public void AMalformedKeyFileIsReplaced()
    {
        var path = Path.Combine(_root, "bad-key.txt");
        File.WriteAllText(path, "short");
        var auth = LocalAuth.LoadOrCreate(path);
        Assert.NotEqual("short", auth.Key);
        Assert.Equal(auth.Key, LocalAuth.ReadKey(path));
    }

    [Fact]
    public void TheCookieIsNotTheKey() => Assert.NotEqual(_auth.Key, _auth.CookieValue);

    // ---- one-time codes ----

    [Fact]
    public void ACodeWorksOnce()
    {
        var code = _auth.IssueCode(1000);
        Assert.True(_auth.RedeemCode(code, 2000));
        Assert.False(_auth.RedeemCode(code, 2000));
    }

    [Fact]
    public void ACodeExpires()
    {
        var code = _auth.IssueCode(1000);
        Assert.False(_auth.RedeemCode(code, 1000 + LocalAuth.CodeLifetimeMs + 1));
        Assert.False(_auth.RedeemCode(code, 1000)); // and is gone after the failed try
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("guess")]
    public void UnknownCodesFail(string? code) => Assert.False(_auth.RedeemCode(code));

    [Fact]
    public void OnlyAFewCodesAreKept()
    {
        var first = _auth.IssueCode(1000);
        for (var i = 0; i < 20; i++) _auth.IssueCode(1001 + i);
        Assert.False(_auth.RedeemCode(first, 1100));
    }

    // ---- the gate ----

    [Theory]
    [InlineData("/api/settings")]
    [InlineData("/api/widget/p/w")]
    public async Task WithoutTheKeyTheApiIsRefused(string path)
    {
        using var res = await Send(HttpMethod.Get, path);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        Assert.Equal(0, _commandRuns);
    }

    [Fact]
    public async Task APhoneHeaderDoesNotAnswerPromptsWithoutTheKey()
    {
        using var res = await Send(HttpMethod.Post, "/api/approvals/1?decision=allow", m => m.Headers.Add("X-PhoneBox-App", "1.0"));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task ForgedBrowserHeadersDoNotHelp()
    {
        using var res = await Send(HttpMethod.Get, "/api/settings", m =>
        {
            m.Headers.Add("Sec-Fetch-Site", "same-origin");
            m.Headers.Add("Sec-Fetch-Mode", "cors");
            m.Headers.Add("Sec-Fetch-Dest", "empty");
        });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task TheKeyHeaderOpensTheApi()
    {
        using var res = await Send(HttpMethod.Get, "/api/settings", m => m.Headers.Add(LocalAuth.HeaderName, _auth.Key));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task AWrongKeyIsRefused()
    {
        using var res = await Send(HttpMethod.Get, "/api/settings", m => m.Headers.Add(LocalAuth.HeaderName, _auth.Key + "x"));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task ALoginCodeSetsACookieThatOpensTheApi()
    {
        using var login = await Send(HttpMethod.Get, "/login?c=" + _auth.IssueCode());
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        var setCookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(_auth.Key, setCookie);
        var cookie = setCookie.Split(';')[0];
        using var res = await Send(HttpMethod.Get, "/api/settings", m => m.Headers.Add("Cookie", cookie));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task ABrowserWithoutTheCookieGetsTheSignInPage()
    {
        using var res = await Send(HttpMethod.Get, "/");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        Assert.Contains("PhoneBox settings are locked", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task HooksNeedTheirOwnKey()
    {
        // without it any program on the computer could put made-up permission cards on the phone
        using (var bare = await Send(HttpMethod.Post, "/api/hooks/claude/permission", m => m.Content = new StringContent("{}")))
            Assert.Equal(HttpStatusCode.Unauthorized, bare.StatusCode);
        using (var wrong = await Send(HttpMethod.Post, "/api/hooks/claude/permission?k=" + new string('a', 43), m => m.Content = new StringContent("{}")))
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        using (var hook = await Send(HttpMethod.Post, "/api/hooks/claude/permission?k=" + _auth.HookKey, m => m.Content = new StringContent("{}")))
            Assert.Equal(HttpStatusCode.OK, hook.StatusCode);
        // the local key itself still opens everything, hooks included
        using (var full = await Send(HttpMethod.Post, "/api/hooks/claude/permission", m => { m.Content = new StringContent("{}"); m.Headers.Add(LocalAuth.HeaderName, _auth.Key); }))
            Assert.Equal(HttpStatusCode.OK, full.StatusCode);
    }

    [Fact]
    public async Task TheHookKeyOpensNothingButTheHooks()
    {
        Assert.NotEqual(_auth.Key, _auth.HookKey);
        Assert.NotEqual(_auth.CookieValue, _auth.HookKey);
        using (var settings = await Send(HttpMethod.Get, "/api/settings?k=" + _auth.HookKey))
            Assert.Equal(HttpStatusCode.Unauthorized, settings.StatusCode);
        using (var asHeader = await Send(HttpMethod.Get, "/api/settings", m => m.Headers.Add(LocalAuth.HeaderName, _auth.HookKey)))
            Assert.Equal(HttpStatusCode.Unauthorized, asHeader.StatusCode);
        using (var answer = await Send(HttpMethod.Post, "/api/approvals/abc?decision=allow&k=" + _auth.HookKey))
            Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
        // a hook path only by POST
        using (var get = await Send(HttpMethod.Get, "/api/hooks/claude/permission?k=" + _auth.HookKey))
            Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
    }

    [Fact]
    public void HookCommandsCarryTheKeyInAQuotedAddress()
    {
        var before = LocalAuth.HookQuery;
        try
        {
            LocalAuth.HookQuery = "";
            Assert.Equal("http://127.0.0.1:8765/api/hooks/x", LocalAuth.HookUrl(8765, "/api/hooks/x"));
            LocalAuth.HookQuery = "?k=abc";
            Assert.Equal("\"http://127.0.0.1:8765/api/hooks/x?k=abc\"", LocalAuth.HookUrl(8765, "/api/hooks/x"));
        }
        finally { LocalAuth.HookQuery = before; }
    }

    [Fact]
    public async Task InfoWithoutTheKeySaysOnlyThatTheAgentRuns()
    {
        using var res = await Send(HttpMethod.Get, "/api/info");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadAsStringAsync();
        Assert.Contains("\"locked\":true", body);
        Assert.DoesNotContain("secret", body);
    }

    [Fact]
    public async Task WebhooksNeedTheWebhookKey()
    {
        using (var none = await Send(HttpMethod.Post, "/api/push"))
            Assert.Equal(HttpStatusCode.Unauthorized, none.StatusCode);
        using (var phoneKey = await Send(HttpMethod.Post, "/api/push", m => m.Headers.Authorization = new AuthenticationHeaderValue("Bearer", WifiKey)))
            Assert.Equal(HttpStatusCode.Unauthorized, phoneKey.StatusCode);
        using (var header = await Send(HttpMethod.Post, "/api/push", m => m.Headers.Authorization = new AuthenticationHeaderValue("Bearer", WebhookKey)))
            Assert.Equal(HttpStatusCode.OK, header.StatusCode);
        using (var query = await Send(HttpMethod.Post, "/api/push?token=" + WebhookKey))
            Assert.Equal(HttpStatusCode.OK, query.StatusCode);
    }
}
