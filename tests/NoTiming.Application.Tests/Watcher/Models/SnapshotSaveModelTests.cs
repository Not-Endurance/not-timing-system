using NoTiming.Application.Contracts.Watcher.Models;

namespace NoTiming.Application.Tests.Watcher.Models;

public sealed class SnapshotSaveModelTests
{
    [Theory]
    [InlineData(null, null, "11:00:05", "11:00:05", null)]
    [InlineData("11:00:05", null, null, "11:00:05", null)]
    [InlineData("11:00:05", "11:00:05", "11:00:09", "11:00:09", null)]
    [InlineData("11:00:05", null, "11:00:05", "11:00:05", null)]
    [InlineData("11:00:05", null, "11:00:03", "11:00:03", "11:00:05")]
    [InlineData("11:00:05", "11:00:01", "11:00:09", "11:00:05", "11:00:09")]
    public void Resolve_WhenTheNumberIsStored_ShouldReplaceOnlyTheTimeItNames(
        string? stored,
        string? replaced,
        string? saved,
        string? kept,
        string? discarded
    )
    {
        var change = new SnapshotSaveModel { Snapshot = At(saved), ReplacedTimestamp = replaced };

        var result = change.Resolve(At(stored));

        Assert.Equal(kept, result.Stored.Timestamp);
        Assert.Equal(discarded, result.DiscardedTimestamp);
    }

    [Fact]
    public void Resolve_WhenTheChangeIsRepeated_ShouldGiveTheSameAnswerAndChangeNothing()
    {
        var change = new SnapshotSaveModel { ChangeId = "capture", Snapshot = At("11:00:05") };
        var correction = new SnapshotSaveModel
        {
            ChangeId = "correction",
            Snapshot = At("11:00:07"),
            ReplacedTimestamp = "11:00:05",
        };
        var corrected = correction.Resolve(change.Resolve(At("11:00:09")).Stored).Stored;

        var repeated = change.Resolve(corrected);

        Assert.Same(corrected, repeated.Stored);
        Assert.Equal("11:00:07", repeated.Stored.Timestamp);
        Assert.Equal("11:00:09", repeated.DiscardedTimestamp);
    }

    static SnapshotModel At(string? time)
    {
        return new SnapshotModel
        {
            Number = 7,
            Name = "Rider",
            Timestamp = time,
        };
    }
}
