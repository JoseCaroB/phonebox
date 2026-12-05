using PhoneBox.Agent;
using Xunit;

public sealed class ActionLogTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pb-actions-" + Guid.NewGuid().ToString("N"));
    private string File_ => Path.Combine(_dir, "actions.json");

    private readonly ActionLogStore ActionLog = new();

    public ActionLogTests()
    {
        Directory.CreateDirectory(_dir);
        ActionLog.Open(File_);
    }

    public void Dispose() => Directory.Delete(_dir, true);

    [Fact]
    public void KeepsTheNewestFirstAndSurvivesARestart()
    {
        ActionLog.Add("command", "Docker", "tapped on the phone");
        ActionLog.Add("kill", "node", "access denied", ok: false);
        var now = ActionLog.Snapshot();
        Assert.Equal(["kill", "command"], now.Select(a => a.Kind));
        Assert.False(now[0].Ok);

        ActionLog.Open(File_); // what a restarted agent reads
        Assert.Equal(["kill", "command"], ActionLog.Snapshot().Select(a => a.Kind));
        ActionLog.Clear();
        ActionLog.Open(File_);
        Assert.Empty(ActionLog.Snapshot());
    }

    [Fact]
    public void KeepsOnlyTheLastEntriesAndCutsLongTexts()
    {
        for (var i = 0; i < ActionLogStore.Max + 20; i++) ActionLog.Add("kill", "p" + i, "1 ended");
        var all = ActionLog.Snapshot();
        Assert.Equal(ActionLogStore.Max, all.Count);
        Assert.Equal("p" + (ActionLogStore.Max + 19), all[0].What);

        ActionLog.Add("approval", new string('x', 5000) + "\nsecond line", "allow");
        var cut = ActionLog.Snapshot()[0];
        Assert.True(cut.What.Length < 400);
        Assert.DoesNotContain('\n', cut.What);
    }

    [Fact]
    public void AKeyPressedAgainAndAgainIsOneLine()
    {
        ActionLog.Add("shortcut", "Volume up", "pressed");
        ActionLog.Add("shortcut", "Volume up", "pressed");
        ActionLog.Add("shortcut", "Volume up", "pressed");
        ActionLog.Add("shortcut", "Mute", "pressed");
        ActionLog.Add("shortcut", "Volume up", "pressed");
        Assert.Equal(["Volume up", "Mute", "Volume up"], ActionLog.Snapshot().Select(a => a.What));
    }

    [Fact]
    public void ADamagedFileStartsAnEmptyList()
    {
        File.WriteAllText(File_, "{ not json");
        ActionLog.Open(File_);
        Assert.Empty(ActionLog.Snapshot());
        ActionLog.Add("kill", "x", "1 ended");
        Assert.Single(ActionLog.Snapshot());
    }
}
