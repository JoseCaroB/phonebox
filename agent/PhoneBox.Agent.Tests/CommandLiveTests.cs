using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PhoneBox.Agent;
using Xunit;

/// <summary>The live output of a running command, its Stop, the Command palette and Settings' Test button.</summary>
public sealed class CommandLiveTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pb-cmd-live-" + Guid.NewGuid().ToString("N"));

    public CommandLiveTests() => Directory.CreateDirectory(_dir);
    public void Dispose() => Directory.Delete(_dir, true);

    private CommandRunner Runner(string type, object options)
    {
        var path = Path.Combine(_dir, "config.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new
        {
            pages = new object[] { new { id = "p", title = "P", enabled = true, widgets = new[] { new { id = "w", type, options } } } },
        }));
        return new CommandRunner(new ConfigStore(path), NullLogger<CommandRunner>.Instance);
    }

    private static async Task<CommandResult> Until(Func<CommandResult> read, Func<CommandResult, bool> done)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var r = read();
        while (!done(r) && !cts.IsCancellationRequested) { await Task.Delay(20); r = read(); }
        return r;
    }

    private const string Slow = "Write-Output 'first'; Start-Sleep -Seconds 30; Write-Output 'never'";
    private const string SlowUnix = "echo first; sleep 30; echo never";

    [Fact]
    public async Task ARunningCommandShowsWhatItPrintedSoFarAndStopsWhenAsked()
    {
        var runner = Runner("command", new { command = Slow, commandUnix = SlowUnix, manual = true, timeout = 60 });
        Assert.False(runner.Cancel("p", "w")); // nothing runs yet
        runner.Get("p", "w", force: true);
        var live = await Until(() => runner.Get("p", "w")!, r => r.Output.Contains("first"));
        Assert.True(live.Running);
        Assert.Equal("first", live.Output);

        Assert.True(runner.Cancel("p", "w"));
        var stopped = await Until(() => runner.Get("p", "w")!, r => !r.Running);
        Assert.False(stopped.Ok);
        Assert.Equal("first\n— stopped", stopped.Output);
        Assert.True(stopped.DurationMs < 20_000);
    }

    [Fact]
    public async Task APaletteEntryRunsOnlyWhenAskedAndGetsThePhonesTextAsAVariableOnly()
    {
        var marker = Path.Combine(_dir, "ran");
        var runner = Runner("palette", new
        {
            commands = new[]
            {
                OperatingSystem.IsWindows() ? "Echo = Write-Output \"got:$env:PB_ARG\"" : "Echo = echo \"got:$PB_ARG\"",
                "no label or command",
                "= nothing",
                OperatingSystem.IsWindows() ? $"Mark = [IO.File]::AppendAllText('{marker}','x'); Write-Output done" : $"Mark = printf x >> '{marker}'; echo done",
            },
        });
        // asked about without an entry, or with one it does not have: no such thing
        Assert.Null(runner.Get("p", "w"));
        Assert.Null(runner.Get("p", "w", true, 2, null));
        Assert.Null(runner.Get("p", "w", true, -1, null));
        // looking at an entry never runs it
        for (var i = 0; i < 3; i++) Assert.False(runner.Get("p", "w", false, 1, null)!.Running);
        await Task.Delay(150);
        Assert.False(File.Exists(marker));

        // the text is data: what would end the command line and start another one is printed, not run
        var hostile = $"x\"; touch '{marker}'; echo \"";
        runner.Get("p", "w", true, 0, hostile);
        var echoed = await Until(() => runner.Get("p", "w", false, 0, null)!, r => !r.Running && r.At != 0);
        Assert.Equal("got:" + hostile, echoed.Output);
        Assert.False(File.Exists(marker));

        runner.Get("p", "w", true, 1, "ignored: this entry takes no text");
        var marked = await Until(() => runner.Get("p", "w", false, 1, null)!, r => !r.Running && r.At != 0);
        Assert.Equal("done", marked.Output);
        Assert.Equal("x", File.ReadAllText(marker));
        // the first entry's result is still there beside the second one's
        Assert.Equal("got:" + hostile, runner.Get("p", "w", false, 0, null)!.Output);
    }

    [Fact]
    public async Task ATextWithControlCharactersOrTooLongIsNotPassedOn()
    {
        var runner = Runner("palette", new { commands = new[] { OperatingSystem.IsWindows() ? "Echo = Write-Output \"got:$env:PB_ARG\"" : "Echo = echo \"got:$PB_ARG\"" } });
        runner.Get("p", "w", true, 0, "a\nb");
        var r = await Until(() => runner.Get("p", "w", false, 0, null)!, x => !x.Running && x.At != 0);
        Assert.Equal("got:", r.Output);
    }

    [Fact]
    public void ThePhoneGetsAPalettesNamesAndNeverItsCommands()
    {
        var w = new WidgetConfig
        {
            Id = "w", Type = "palette",
            Options = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""{"title":"Ops","timeout":30,"confirm":true,"commands":["Restart = Restart-Service spooler","Ping = ping $env:PB_ARG"]}"""),
        };
        var shown = JsonSerializer.Serialize(StackWidgets.PublicOptions(w));
        Assert.DoesNotContain("spooler", shown);
        Assert.DoesNotContain("ping", shown);
        Assert.DoesNotContain("commands", shown);
        Assert.Contains("\"label\":\"Restart\",\"arg\":false", shown);
        Assert.Contains("\"label\":\"Ping\",\"arg\":true", shown);
        Assert.Contains("\"confirm\":true", shown);
    }

    [Fact]
    public async Task SettingsCanTestACommandBeforeItIsSaved()
    {
        var runner = Runner("command", new { command = "x" });
        var ok = await runner.TestAsync(OperatingSystem.IsWindows() ? "Write-Output \"hi $env:PB_ARG\"" : "echo \"hi $PB_ARG\"", 10, "there");
        Assert.True(ok.Ok);
        Assert.Equal("hi there", ok.Output);
        var bad = await runner.TestAsync("exit 3", 10);
        Assert.False(bad.Ok);
    }

    [Fact]
    public void APhoneReachesTheWidgetsRoutesButNeverTheTestButtonOrTheDiagnostics()
    {
        Assert.True(Lan.AllowedOverLan(new Microsoft.AspNetCore.Http.PathString("/api/widget/p/w/run")));
        Assert.True(Lan.AllowedOverLan(new Microsoft.AspNetCore.Http.PathString("/api/widget/p/w/cancel")));
        Assert.True(Lan.AllowedOverLan(new Microsoft.AspNetCore.Http.PathString("/api/widget/p/w/term/exec")));
        // a phone must not be able to hand this computer a command of its own, or read what it knows about the link
        Assert.False(Lan.AllowedOverLan(new Microsoft.AspNetCore.Http.PathString("/api/command/test")));
        Assert.False(Lan.AllowedOverLan(new Microsoft.AspNetCore.Http.PathString("/api/diagnostics")));
        Assert.False(Lan.AllowedOverLan(new Microsoft.AspNetCore.Http.PathString("/api/actions")));
    }

    [Fact]
    public void TheEndOfALongOutputIsWhatALiveViewKeeps()
    {
        Assert.Equal("abc", CommandRunner.TailOutput("abc", 5));
        Assert.Equal("…cdefg", CommandRunner.TailOutput("abcdefg", 5));
        // never half of a pair
        Assert.Equal("…b", CommandRunner.TailOutput("a\U0001F600b", 2));
    }
}
