using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using NC.Application.CRUD.Ports;
using NC.Localization;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using NoTiming.Domain.Watcher;
using NoTiming.Shared.Localization.Resources;
using NoTiming.Ui.Application.Features.Core.Dashboard;
using NoTiming.Ui.Application.Tests.Features.Core.Dashboard.Harness;

namespace NoTiming.Ui.Application.Tests.Features.Core.Dashboard;

public sealed class SnapshotDraftsTests : IDisposable
{
    const int EVENT_ID = 9;

    readonly FakeUserSessions _server = new();
    readonly FakeBrowserStorage _browser = new();
    readonly FakeAuthentication _authentication = new();
    readonly RecordingNotifier _notifier = new();

    public SnapshotDraftsTests()
    {
        var services = new ServiceCollection().AddLogging().AddNLocalization<LocalizedStrings>(null!);
        LocalizationHelper.Configure(services.BuildServiceProvider().GetRequiredService<IStringLocalizer>());
    }

    public void Dispose()
    {
        LocalizationHelper.Clear();
    }

    [Fact]
    public async Task Save_WhenTheServerRefusesOneChange_ShouldKeepItAndStillSendTheOnesAfterIt()
    {
        _server.OnSave = number =>
        {
            if (number == 1)
            {
                throw new RefusedException("No.", 403);
            }
        };
        using var drafts = await Open();

        drafts.Save(Captured(1));
        drafts.Save(Captured(2));

        Assert.Equal(2, Assert.Single(_server.State.SnapshotSelections).Number);
        Assert.Equal([1, 2], drafts.Selections.Select(x => x.Number).Order());
        Assert.Equal(1, drafts.UnsavedCount);
        Assert.Contains("#1", Assert.Single(_notifier.Errors));
    }

    [Fact]
    public async Task Save_WhenTheSignInWasLost_ShouldSendItAgainLater()
    {
        _server.OnSave = _ => throw new UnauthorizedException("Sign in.");
        using var drafts = await Open();
        drafts.Save(Captured(1));
        _server.OnSave = _ => { };

        await drafts.Load(EVENT_ID);

        Assert.Equal("11:00:01", Assert.Single(_server.State.SnapshotSelections).Timestamp);
        Assert.Empty(_notifier.Errors);
        Assert.Equal(0, drafts.UnsavedCount);
    }

    [Fact]
    public async Task Save_WhenTheBrowserCannotStoreMore_ShouldWarnAndStillSend()
    {
        _browser.IsFull = true;
        using var drafts = await Open();

        drafts.Save(Captured(1));

        Assert.Single(_notifier.Warnings);
        Assert.Equal(1, Assert.Single(_server.State.SnapshotSelections).Number);
    }

    [Fact]
    public async Task Save_WhenAnotherDeviceCapturedAnEarlierTime_ShouldShowItAndNameBothTimes()
    {
        using var drafts = await Open();
        _server.State.Save(new() { Snapshot = new() { Number = 1, Name = "Rider", Timestamp = "10:59:59" } });

        drafts.Save(Captured(1));

        Assert.Equal("10:59:59", Assert.Single(drafts.Selections).Timestamp?.ToString());
        var warning = Assert.Single(_notifier.Warnings);
        Assert.Contains("10:59:59", warning);
        Assert.Contains("11:00:01", warning);
    }

    [Fact]
    public async Task Load_WhenATimeIsCapturedWhileTheListIsRead_ShouldKeepIt()
    {
        using var drafts = await Open();
        var answer = new TaskCompletionSource();
        _server.OnRead = () => answer.Task;
        var reading = drafts.Load(EVENT_ID);

        drafts.Save(Captured(1));
        answer.SetResult();
        await reading;

        Assert.Equal("11:00:01", Assert.Single(drafts.Selections).Timestamp?.ToString());
    }

    [Fact]
    public async Task Load_WhenThePersonCannotBeRead_ShouldShowTheUnsavedTimesOfTheLastOne()
    {
        _server.OnSave = _ => throw new StoreException("Unreachable.");
        using (var closedPage = await Open())
        {
            closedPage.Save(Captured(1));
        }

        _authentication.IsUnreachable = true;
        _server.OnRead = () => throw new StoreException("Unreachable.");
        using var drafts = await Open();

        Assert.Equal("11:00:01", Assert.Single(drafts.Selections).Timestamp?.ToString());
        Assert.Equal(1, drafts.UnsavedCount);
    }

    [Fact]
    public async Task MarkSent_WhenTheAnswerIsLost_ShouldRepeatTheSameChange()
    {
        using var drafts = await Open();
        drafts.Save(Captured(1));
        _server.OnSent = () => throw new StoreException("The answer was lost.");
        drafts.MarkSent(new SnapshotGroup(drafts.Selections, SnapshotType.Arrive));
        _server.OnSent = () => { };

        await drafts.Load(EVENT_ID);

        Assert.Equal(2, _server.SentChangeIds.Count);
        Assert.Single(_server.SentChangeIds.Distinct());
        Assert.Single(drafts.History);
        Assert.Empty(drafts.Selections);
    }

    [Fact]
    public async Task Clear_WhenThereAreUnsavedTimes_ShouldShowNothingUntilTheEventIsLoadedAgain()
    {
        _server.OnSave = _ => throw new StoreException("Unreachable.");
        using var drafts = await Open();
        drafts.Save(Captured(1));

        drafts.Clear();
        var shownAfterClear = drafts.Selections.Count;
        await drafts.Load(EVENT_ID);

        Assert.Equal(0, shownAfterClear);
        Assert.Equal(1, Assert.Single(drafts.Selections).Number);
    }

    [Fact]
    public async Task Remove_WhenTheServerRefusedTheTime_ShouldForgetIt()
    {
        _server.OnSave = _ => throw new RefusedException("No.", 403);
        using var drafts = await Open();
        drafts.Save(Captured(1));

        drafts.Remove(drafts.Selections.Single());

        Assert.Empty(drafts.Selections);
        Assert.Equal(0, drafts.UnsavedCount);
    }

    async Task<SnapshotDrafts> Open()
    {
        var drafts = new SnapshotDrafts(
            _server,
            _browser,
            _authentication,
            _notifier,
            TimeProvider.System,
            NullLogger<SnapshotDrafts>.Instance
        );
        await drafts.Load(EVENT_ID);
        return drafts;
    }

    static Snapshot Captured(int number)
    {
        return new Snapshot(number, "Rider", null, new Timestamp("11:00:01"));
    }
}
