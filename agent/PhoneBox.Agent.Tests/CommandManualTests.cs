using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PhoneBox.Agent;
using Xunit;

public sealed class CommandManualTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pb-cmd-manual-" + Guid.NewGuid().ToString("N"));

    public CommandManualTests() => Directory.CreateDirectory(_dir);
    public void Dispose() => Directory.Delete(_dir, true);

    private CommandRunner Runner(object options)
    {
        var path = Path.Combine(_dir, "config.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new
        {
            pages = new object[] { new { id = "p", title = "P", enabled = true, widgets = new[] { new { id = "w", type = "command", options } } } },
        }));
        return new CommandRunner(new ConfigStore(path), NullLogger<CommandRunner>.Instance);
    }

    private static async Task<CommandResult> Finished(CommandRunner runner, bool force = false)
    {
        var r = runner.Get("p", "w", force)!;
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        while ((r.Running || r.At == 0) && !cts.IsCancellationRequested) { await Task.Delay(20); r = runner.Get("p", "w")!; }
        return r;
    }

    [Fact]
    public async Task ACommandSetToRunOnlyWhenTappedNeverRunsByItself()
    {
        var marker = Path.Combine(_dir, "ran");
        var runner = Runner(new
        {
            command = $"[IO.File]::AppendAllText('{marker}','x'); Write-Output 'done'",
            commandUnix = $"printf x >> '{marker}'; echo done",
            interval = 5, manual = true,
        });
        // the phone asks for the output again and again while the page is open
        for (var i = 0; i < 5; i++)
        {
            var idle = runner.Get("p", "w")!;
            Assert.False(idle.Running);
            Assert.Equal(0, idle.At);
        }
        await Task.Delay(200);
        Assert.False(File.Exists(marker));

        var tapped = await Finished(runner, force: true);
        Assert.Equal("done", tapped.Output);
        Assert.Equal("x", File.ReadAllText(marker));

        // an old result does not start a run either, however stale it is
        Assert.False(runner.Get("p", "w")!.Running);
        await Task.Delay(200);
        Assert.Equal("x", File.ReadAllText(marker));
    }

    [Fact]
    public async Task ACommandIsStoppedAfterItsOwnTimeLimit()
    {
        var runner = Runner(new { command = "Start-Sleep -Seconds 30", commandUnix = "sleep 30", interval = 5, timeout = 1 });
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var r = await Finished(runner);
        Assert.False(r.Ok);
        Assert.Equal("timed out after 1 s", r.Output);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(20));
    }

    [Fact]
    public void ThePhoneLearnsHowAWidgetRunsButNeverItsCommand()
    {
        var path = Path.Combine(_dir, "config.json");
        File.WriteAllText(path, """
            { "pages": [ { "id": "p", "title": "P", "widgets": [ { "id": "w", "type": "command", "x": 0, "y": 0, "w": 3, "h": 2,
              "options": { "command": "secret.ps1", "commandUnix": "secret.sh", "title": "T", "interval": 30, "manual": true, "confirm": true, "timeout": 60 } } ] } ] }
            """);
        var widget = new ConfigStore(path).Get().Pages[0].Widgets![0];
        var shown = StackWidgets.PublicOptions(widget)!;
        Assert.Equal(["confirm", "interval", "manual", "title"], shown.Keys.Order());
    }
}
