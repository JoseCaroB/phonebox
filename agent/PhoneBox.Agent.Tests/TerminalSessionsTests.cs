using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PhoneBox.Agent;
using Xunit;

public sealed class TerminalSessionsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pb-term-" + Guid.NewGuid().ToString("N"));
    private long _now = 1_000_000;

    public TerminalSessionsTests() => Directory.CreateDirectory(_dir);
    public void Dispose() => Directory.Delete(_dir, true);

    private TerminalSessions Terminal(object options, bool enabled = true)
    {
        var path = Path.Combine(_dir, "config.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new
        {
            pages = new object[]
            {
                new { id = "home", title = "Home", enabled = true, widgets = Array.Empty<object>() },
                new { id = "p", title = "P", enabled, widgets = new object[] { new { id = "t", type = "terminal", options } } },
            },
        }));
        return new TerminalSessions(new ConfigStore(path), NullLogger<TerminalSessions>.Instance) { Now = () => _now };
    }

    private static async Task<string> Printed(TerminalSessions term, string token, string wanted)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var text = "";
        while (!text.Contains(wanted) && !cts.IsCancellationRequested) { await Task.Delay(30); text = term.Read("p", "t", token, 0)?.Text ?? ""; }
        return text;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("123")]            // too short
    [InlineData("12ab")]           // not digits
    [InlineData("1234567890123")]  // too long
    public void WithoutAProperPinTheTerminalIsOff(string? pin)
    {
        using var term = Terminal(new { pin });
        Assert.Equal((null, "off", 0), term.Open("p", "t", pin));
        Assert.Equal((null, "off", 0), term.Open("p", "t", ""));
    }

    [Fact]
    public void AHiddenPageOrAnotherWidgetHasNoTerminal()
    {
        using var hidden = Terminal(new { pin = "2468" }, enabled: false);
        Assert.Equal("off", hidden.Open("p", "t", "2468").Error);
        using var term = Terminal(new { pin = "2468" });
        Assert.Equal("off", term.Open("p", "other", "2468").Error);
    }

    [Fact]
    public void FiveWrongPinsLockItForTenMinutesEvenForTheRightOne()
    {
        using var term = Terminal(new { pin = "2468" });
        for (var i = 0; i < 4; i++) Assert.Equal("pin", term.Open("p", "t", "0000").Error);
        var fifth = term.Open("p", "t", "0000");
        Assert.Equal("locked", fifth.Error);
        Assert.Equal(600, fifth.LockedSeconds);
        Assert.Equal("locked", term.Open("p", "t", "2468").Error);
        _now += 9 * 60_000;
        Assert.Equal("locked", term.Open("p", "t", "2468").Error);
        Assert.InRange(term.LockedSeconds("p", "t"), 1, 60);
        _now += 61_000;
        Assert.NotNull(term.Open("p", "t", "2468").Token);
    }

    [Fact]
    public void ARightPinForgivesTheWrongOnesBeforeIt()
    {
        using var term = Terminal(new { pin = "2468" });
        for (var i = 0; i < 4; i++) Assert.Equal("pin", term.Open("p", "t", "1111").Error);
        Assert.NotNull(term.Open("p", "t", "2468").Token);
        for (var i = 0; i < 4; i++) Assert.Equal("pin", term.Open("p", "t", "1111").Error);
    }

    [Fact]
    public async Task LinesRunInOneShellThatKeepsItsStateAndOnlyWithTheToken()
    {
        using var term = Terminal(new { pin = "2468" });
        var token = term.Open("p", "t", "2468").Token!;
        Assert.False(term.Exec("p", "t", "not-the-token", "echo no"));
        Assert.False(term.Exec("p", "t", null, "echo no"));
        Assert.Null(term.Read("p", "t", "not-the-token", 0));

        Assert.True(term.Exec("p", "t", token, OperatingSystem.IsWindows() ? "$pbv = 'kept'" : "pbv=kept"));
        Assert.True(term.Exec("p", "t", token, OperatingSystem.IsWindows() ? "Write-Output \"value:$pbv\"" : "echo \"value:$pbv\""));
        var text = await Printed(term, token, "value:kept");
        Assert.Contains("value:kept", text);
        // the lines typed are echoed, so the phone shows one transcript
        Assert.Contains("> " + (OperatingSystem.IsWindows() ? "$pbv = 'kept'" : "pbv=kept") + "\n", text);
        // reading from where the last answer ended gives only what is new
        var next = term.Read("p", "t", token, 0)!.Next;
        Assert.Equal("", term.Read("p", "t", token, next)!.Text);

        // a line with a control character is not typed
        Assert.False(term.Exec("p", "t", token, "echo a\u001bb"));
    }

    [Fact]
    public async Task StopEndsWhatRunsAndTheNextLineStartsAFreshShell()
    {
        using var term = Terminal(new { pin = "2468" });
        var token = term.Open("p", "t", "2468").Token!;
        term.Exec("p", "t", token, OperatingSystem.IsWindows() ? "Write-Output started; Start-Sleep -Seconds 60" : "echo started; sleep 60");
        await Printed(term, token, "started\n");
        Assert.True(term.Read("p", "t", token, 0)!.Alive);
        Assert.True(term.Stop("p", "t", token));
        Assert.False(term.Read("p", "t", token, 0)!.Alive);
        Assert.Contains("— stopped", term.Read("p", "t", token, 0)!.Text);
        term.Exec("p", "t", token, "echo again");
        Assert.Contains("again", await Printed(term, token, "\nagain"));
    }

    [Fact]
    public void AnIdleSessionEndsAndANewOneReplacesTheOld()
    {
        using var term = Terminal(new { pin = "2468", idle = 2 });
        var first = term.Open("p", "t", "2468").Token!;
        var second = term.Open("p", "t", "2468").Token!;
        Assert.NotEqual(first, second);
        Assert.Null(term.Read("p", "t", first, 0));
        Assert.NotNull(term.Read("p", "t", second, 0));
        // reading does not keep it open: only typing does
        _now += 119_000;
        Assert.NotNull(term.Read("p", "t", second, 0));
        _now += 2_000;
        Assert.Null(term.Read("p", "t", second, 0));
        Assert.False(term.Exec("p", "t", second, "echo late"));
    }

    [Fact]
    public void TheLockButtonClosesOnlyItsOwnSession()
    {
        using var term = Terminal(new { pin = "2468" });
        var token = term.Open("p", "t", "2468").Token!;
        Assert.False(term.Close("p", "t", "someone-else"));
        Assert.NotNull(term.Read("p", "t", token, 0));
        Assert.True(term.Close("p", "t", token));
        Assert.Null(term.Read("p", "t", token, 0));
    }

    [Fact]
    public void ThePhoneLearnsOnlyWhetherAPinIsSet()
    {
        var w = new WidgetConfig { Id = "t", Type = "terminal", Options = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""{"title":"Shell","pin":"97531","idle":5}""") };
        var shown = JsonSerializer.Serialize(StackWidgets.PublicOptions(w));
        Assert.DoesNotContain("97531", shown);
        Assert.DoesNotContain("pin", shown);
        Assert.Contains("\"ready\":true", shown);
        // the quick commands are shown as buttons, so they do go
        w.Options = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""{"pin":"97531","snippets":["git status"]}""");
        Assert.Contains("git status", JsonSerializer.Serialize(StackWidgets.PublicOptions(w)));
        w.Options = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""{"pin":"12"}""");
        Assert.Contains("\"ready\":false", JsonSerializer.Serialize(StackWidgets.PublicOptions(w)));
    }
}
