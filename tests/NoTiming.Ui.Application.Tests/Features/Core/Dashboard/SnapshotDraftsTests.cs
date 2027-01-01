using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using NC.Application.CRUD.Ports;
using NC.Blazor.Client.Browser;
using NC.Localization;
using NC.Notify;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Application.UserSession;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using NoTiming.Domain.Watcher;
using NoTiming.Shared.Localization.Resources;
using NoTiming.Ui.Application.Features.Core.Dashboard;

namespace NoTiming.Ui.Application.Tests.Features.Core.Dashboard;

public sealed class SnapshotDraftsTests : IDisposable
{
    const int EVENT_ID = 9;
    const int OTHER_EVENT_ID = 10;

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

        drafts.Save(Captured(1), seen: null);
        drafts.Save(Captured(2), seen: null);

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
        drafts.Save(Captured(1), seen: null);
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

        drafts.Save(Captured(1), seen: null);

        Assert.Single(_notifier.Warnings);
        Assert.Equal(1, Assert.Single(_server.State.SnapshotSelections).Number);
    }

    [Fact]
    public async Task Save_WhenAnotherDeviceCapturedAnEarlierTime_ShouldShowItAndNameBothTimes()
    {
        using var drafts = await Open();
        _server.State.Save(
            new()
            {
                Snapshot = new()
                {
                    Number = 1,
                    Name = "Rider",
                    Timestamp = "10:59:59",
                },
            }
        );

        drafts.Save(Captured(1), seen: null);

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

        drafts.Save(Captured(1), seen: null);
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
            closedPage.Save(Captured(1), seen: null);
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
        drafts.Save(Captured(1), seen: null);
        _server.OnSent = () => throw new StoreException("The answer was lost.");
        drafts.MarkSent(EVENT_ID, new SnapshotGroup(drafts.Selections, SnapshotType.Arrive));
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
        drafts.Save(Captured(1), seen: null);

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
        drafts.Save(Captured(1), seen: null);

        drafts.Remove(drafts.Selections.Single());

        Assert.Empty(drafts.Selections);
        Assert.Equal(0, drafts.UnsavedCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Change_WhenAnotherDevicesTimeReplacedTheOneThePersonSaw_ShouldKeepThatTime(bool isRemoval)
    {
        using var drafts = await Open();
        drafts.Save(Captured(1, "11:00:05"), seen: null);
        var seen = drafts.Selections.Single();
        _server.State.SnapshotSelections =
        [
            new()
            {
                Number = 1,
                Name = "Rider",
                Timestamp = "11:00:03",
            },
        ];
        await drafts.Load(EVENT_ID);

        if (isRemoval)
        {
            drafts.Remove(seen);
        }
        else
        {
            drafts.Save(Captured(1, "11:00:06"), seen.Timestamp);
        }

        Assert.Equal("11:00:03", Assert.Single(_server.State.SnapshotSelections).Timestamp);
        Assert.Equal("11:00:03", Assert.Single(drafts.Selections).Timestamp?.ToString());
    }

    [Fact]
    public async Task Save_WhenItCorrectsARefusedTime_ShouldShowAndStoreTheCorrection()
    {
        using var drafts = await Open();
        drafts.Save(Captured(1, "11:00:03"), seen: null);
        _server.OnSave = _ => throw new RefusedException("No.", 403);
        drafts.Save(Captured(1, "11:00:04"), new Timestamp("11:00:03"));
        _server.OnSave = _ => { };

        drafts.Save(Captured(1, "11:00:09"), new Timestamp("11:00:04"));

        Assert.Equal("11:00:09", Assert.Single(_server.State.SnapshotSelections).Timestamp);
        Assert.Equal("11:00:09", Assert.Single(drafts.Selections).Timestamp?.ToString());
        Assert.Equal(0, drafts.UnsavedCount);
    }

    [Fact]
    public async Task Load_WhenTheServerNoLongerRefuses_ShouldSendTheTime()
    {
        _server.OnSave = _ => throw new RefusedException("No.", 403);
        using var drafts = await Open();
        drafts.Save(Captured(1), seen: null);
        _server.OnSave = _ => { };

        await drafts.Load(EVENT_ID);

        Assert.Equal("11:00:01", Assert.Single(_server.State.SnapshotSelections).Timestamp);
    }

    [Fact]
    public async Task Save_WhenTheAnswerWasLostAndTheTimeWasCorrectedMeanwhile_ShouldKeepTheCorrection()
    {
        using var drafts = await Open();
        _server.OnSaved = () => throw new StoreException("The answer was lost.");
        drafts.Save(Captured(1, "11:00:01"), seen: null);
        _server.OnSaved = () => { };
        _server.State.Save(
            new()
            {
                ChangeId = "correction",
                Snapshot = new()
                {
                    Number = 1,
                    Name = "Rider",
                    Timestamp = "11:00:05",
                },
                ReplacedTimestamp = "11:00:01",
            }
        );

        await drafts.Load(EVENT_ID);

        Assert.Equal("11:00:05", Assert.Single(_server.State.SnapshotSelections).Timestamp);
        Assert.Equal("11:00:05", Assert.Single(drafts.Selections).Timestamp?.ToString());
        Assert.Empty(_notifier.Warnings);
    }

    [Fact]
    public async Task MarkSent_WhenAnotherEventWasOpenedMeanwhile_ShouldAddItToTheEventItWasSentFor()
    {
        using var drafts = await Open();
        drafts.Save(Captured(1), seen: null);
        var group = new SnapshotGroup(drafts.Selections, SnapshotType.Arrive);
        drafts.Clear();
        await drafts.Load(OTHER_EVENT_ID);

        drafts.MarkSent(EVENT_ID, group);

        Assert.Single(_server.State.SnapshotHistory);
        Assert.Empty(_server.State.SnapshotSelections);
        Assert.Empty(_server.For(OTHER_EVENT_ID).SnapshotHistory);
        Assert.Empty(drafts.History);
    }

    [Fact]
    public async Task Load_WhenThePreviousEventHasUnsavedTimes_ShouldSendThemToThatEventAndShowNone()
    {
        _server.OnSave = _ => throw new StoreException("Unreachable.");
        using var drafts = await Open();
        drafts.Save(Captured(1), seen: null);
        _server.OnSave = _ => { };

        drafts.Clear();
        await drafts.Load(OTHER_EVENT_ID);

        Assert.Equal("11:00:01", Assert.Single(_server.State.SnapshotSelections).Timestamp);
        Assert.Empty(_server.For(OTHER_EVENT_ID).SnapshotSelections);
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

    static Snapshot Captured(int number, string time = "11:00:01")
    {
        return new Snapshot(number, "Rider", null, new Timestamp(time));
    }

    /// <summary>A server that keeps one person's session in memory, and that a test can make fail or wait.</summary>
    sealed class FakeUserSessions : INoTimingUserSessionRepository
    {
        readonly Dictionary<int, NoTimingUserSessionStateModel> _states = [];

        public NoTimingUserSessionStateModel State => For(EVENT_ID);
        public List<string> SentChangeIds { get; } = [];

        /// <summary>Runs before a change is applied. What it throws is the answer.</summary>
        public Action<int> OnSave { get; set; } = _ => { };

        /// <summary>Runs after a time was saved, so what it throws is a lost answer.</summary>
        public Action OnSaved { get; set; } = () => { };

        /// <summary>Runs after a group was added, so what it throws is a lost answer.</summary>
        public Action OnSent { get; set; } = () => { };
        public Func<Task> OnRead { get; set; } = () => Task.CompletedTask;

        public NoTimingUserSessionStateModel For(int eventId)
        {
            if (!_states.TryGetValue(eventId, out var state))
            {
                _states[eventId] = state = new NoTimingUserSessionStateModel();
            }

            return state;
        }

        public Task<NoTimingUserSessionModel?> ReadByUserIdentifier(string userIdentifier)
        {
            throw new NotSupportedException();
        }

        public async Task<NoTimingUserSessionModel?> ReadByUserIdentifier(string userIdentifier, int eventId)
        {
            var session = new NoTimingUserSessionModel { UserIdentifier = userIdentifier, EventId = eventId };
            session.ReplaceState(For(eventId).Copy());
            await OnRead();
            return session;
        }

        public Task<SnapshotSaveResultModel> SaveSnapshot(
            int eventId,
            SnapshotSaveModel change,
            CancellationToken cancellationToken = default
        )
        {
            OnSave(change.Snapshot.Number);
            var result = change.Resolve(
                For(eventId).SnapshotSelections.FirstOrDefault(x => x.Number == change.Snapshot.Number)
            );
            For(eventId).Save(change);
            OnSaved();
            return Task.FromResult(result);
        }

        public Task<SnapshotModel?> RemoveSnapshot(
            int eventId,
            SnapshotRemovalModel change,
            CancellationToken cancellationToken = default
        )
        {
            For(eventId).Remove(change);
            return Task.FromResult(For(eventId).SnapshotSelections.FirstOrDefault(x => x.Number == change.Number));
        }

        public Task AppendSent(int eventId, SentSnapshotsModel change, CancellationToken cancellationToken = default)
        {
            SentChangeIds.Add(change.Group.ChangeId!);
            For(eventId).AddSent(change);
            OnSent();
            return Task.CompletedTask;
        }

        public Task Watch(string userIdentifier, int eventId, int participationId)
        {
            throw new NotSupportedException();
        }

        public Task Unwatch(string userIdentifier, int eventId, int participationId)
        {
            throw new NotSupportedException();
        }

        public Task Delete(NoTimingUserSessionModel item)
        {
            throw new NotSupportedException();
        }
    }

    sealed class FakeBrowserStorage : IBrowserLocalStorage
    {
        readonly Dictionary<string, string> _values = [];

        public bool IsFull { get; set; }

        public Task<IReadOnlyList<string>> ReadKeys(string prefix)
        {
            return Task.FromResult<IReadOnlyList<string>>(
                _values.Keys.Where(x => x.StartsWith(prefix, StringComparison.Ordinal)).ToArray()
            );
        }

        public Task<string?> Read(string key)
        {
            return Task.FromResult(_values.GetValueOrDefault(key));
        }

        public Task<bool> Write(string key, string? value)
        {
            if (value == null)
            {
                _values.Remove(key);
                return Task.FromResult(true);
            }

            if (!IsFull)
            {
                _values[key] = value;
            }

            return Task.FromResult(!IsFull);
        }

        public Task Clear(string key)
        {
            return Write(key, null);
        }
    }

    sealed class FakeAuthentication : AuthenticationStateProvider
    {
        public bool IsUnreachable { get; set; }

        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            if (IsUnreachable)
            {
                throw new HttpRequestException("The server could not be reached.");
            }

            var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "7")], "test");
            return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
        }
    }

    sealed class RecordingNotifier : INotifier
    {
        public List<string> Warnings { get; } = [];
        public List<string> Errors { get; } = [];

        public void Inform(string message) { }

        public void Success(string message) { }

        public void Warn(string message)
        {
            Warnings.Add(message);
        }

        public void Warn(IEnumerable<string> messages)
        {
            Warnings.AddRange(messages);
        }

        public void Error(string message)
        {
            Errors.Add(message);
        }

        public void Error(Exception ex)
        {
            Errors.Add(ex.Message);
        }
    }
}
