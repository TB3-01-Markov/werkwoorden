using Werkwoorden.Domain.Progress;

namespace Werkwoorden.Tests.Domain;

public class ProgressSnapshotTests
{
    [Fact]
    public void Same_mistake_is_stored_once_and_its_streak_restarts()
    {
        var snapshot = new ProgressSnapshot();
        var now = DateTimeOffset.UnixEpoch;

        snapshot.AddMistake("lopen", Modes.Kaarten, null, now);
        snapshot.Mistakes[0].CorrectInRow = 2;
        snapshot.AddMistake("lopen", Modes.Kaarten, null, now.AddDays(1));
        snapshot.AddMistake("lopen", Modes.Kiezen, "s-1", now);

        Assert.Equal(2, snapshot.Mistakes.Count);
        Assert.Equal(0, snapshot.Mistakes[0].CorrectInRow);
    }
}
