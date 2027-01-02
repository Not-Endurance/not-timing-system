using System.Globalization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging;
using NC.Application.Authentication.User;
using NC.Application.CRUD.Ports;
using NC.Blazor.Client.Browser;
using NC.Domain.Exceptions;
using NC.Events;
using NC.Exceptions;
using NC.Injection;
using NC.Notify;
using NC.Serialization.JSON;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Application.UserSession;
using NoTiming.Domain.Objects;
using NoTiming.Domain.Watcher;

namespace NoTiming.Ui.Application.Features.Core.Dashboard;

/// <summary>
/// What is shown is always the last list read from the server with the unsaved changes applied on top, by the same rule the
/// server uses. A change leaves the unsaved ones only when the server confirms it.
/// </summary>
public sealed class SnapshotDrafts : ISnapshotDrafts, IScoped, IDisposable
{
    const string USER_KEY = "notiming.snapshots.user";
    const string CHANGE_KEY = "notiming.snapshots.unsaved";
    static readonly TimeSpan RETRY_INTERVAL = TimeSpan.FromSeconds(8);
    static readonly TimeSpan REQUEST_TIMEOUT = TimeSpan.FromSeconds(10);

    // _server is held while talking to the server, so a list is never read while a change is on its way.
    // _state guards every field that changes.
    readonly INoTimingUserSessionRepository _sessions;
    readonly IBrowserLocalStorage _browser;
    readonly AuthenticationStateProvider _authentication;
    readonly INotifier _notifier;
    readonly TimeProvider _time;
    readonly ILogger<SnapshotDrafts> _logger;
    readonly Event _changed = new();
    readonly SemaphoreSlim _server = new(1, 1);
    readonly object _state = new();
    readonly List<UnsavedSnapshotChange> _unsaved = [];
    Dictionary<SnapshotGroupModel, SnapshotGroup> _groups = [];
    NoTimingUserSessionStateModel _stored = new();
    ITimer? _retry;
    string? _userIdentifier;
    int? _eventId;
    long _lastChangeTicks;
    bool _hasWarnedAboutBrowser;
    bool _isSendWaiting;
    bool _isStoredStale;
    bool _isDisposed;

    public SnapshotDrafts(
        INoTimingUserSessionRepository sessions,
        IBrowserLocalStorage browser,
        AuthenticationStateProvider authentication,
        INotifier notifier,
        TimeProvider time,
        ILogger<SnapshotDrafts> logger
    )
    {
        _sessions = sessions;
        _browser = browser;
        _authentication = authentication;
        _notifier = notifier;
        _time = time;
        _logger = logger;
    }

    public IEventSubscriber ObservableEvent => _changed;
    public IReadOnlyList<Snapshot> Selections { get; private set; } = [];
    public IReadOnlyList<SnapshotGroup> History { get; private set; } = [];
    public int UnsavedCount { get; private set; }

    public async Task Load(int eventId)
    {
        await _server.WaitAsync();
        try
        {
            lock (_state)
            {
                if (_eventId != eventId)
                {
                    _eventId = eventId;
                    _stored = new NoTimingUserSessionStateModel();
                }

                _isStoredStale = true;
            }

            await ResolveUser();
            await RestoreFromBrowser(eventId);
            lock (_state)
            {
                // The reason may be gone, for example when another person was signed in for a moment.
                foreach (var change in _unsaved.Where(x => x.EventId == eventId))
                {
                    change.IsRefused = false;
                }
            }

            Show();
            await ReadStored();
        }
        finally
        {
            _server.Release();
        }

        RequestSend();
    }

    public void Save(Snapshot snapshot, Timestamp? seen)
    {
        GuardHelper.ThrowIfDefault(snapshot);
        var eventId = GetLoadedEvent();
        var corrected = TakeRefused(eventId, snapshot.Number, seen?.ToString());
        Add(
            eventId,
            new UnsavedSnapshotChange
            {
                Save = new SnapshotSaveModel
                {
                    Snapshot = SnapshotModel.MapFrom(snapshot),
                    ReplacedTimestamp = GetTimeBefore(corrected, seen),
                },
                Corrected = corrected,
            }
        );
    }

    public void Remove(Snapshot seen)
    {
        GuardHelper.ThrowIfDefault(seen);
        var eventId = GetLoadedEvent();
        var corrected = TakeRefused(eventId, seen.Number, seen.Timestamp?.ToString());
        Add(
            eventId,
            new UnsavedSnapshotChange
            {
                Removal = new SnapshotRemovalModel
                {
                    Number = seen.Number,
                    Timestamp = GetTimeBefore(corrected, seen.Timestamp),
                },
                Corrected = corrected,
            }
        );
    }

    public void MarkSent(int eventId, SnapshotGroup group)
    {
        GuardHelper.ThrowIfDefault(group);
        var model = SnapshotGroupModel.MapFrom(group);
        model.ChangeId = Guid.NewGuid().ToString("N");
        lock (_state)
        {
            if (eventId == _eventId)
            {
                _groups[model] = group;
            }
        }

        Add(eventId, new UnsavedSnapshotChange { Sent = new SentSnapshotsModel { Group = model } });
    }

    public void Clear()
    {
        lock (_state)
        {
            _eventId = null;
            _stored = new NoTimingUserSessionStateModel();
            _isStoredStale = false;
        }

        Show();
    }

    public void Dispose()
    {
        lock (_state)
        {
            _isDisposed = true;
            _retry?.Dispose();
        }
    }

    void Add(int eventId, UnsavedSnapshotChange change)
    {
        lock (_state)
        {
            change.EventId = eventId;
            change.Id = NextChangeId();
            if (change.Save != null)
            {
                change.Save.ChangeId = change.Id;
            }

            if (_userIdentifier != null)
            {
                change.SetUser(_userIdentifier);
            }

            _unsaved.Add(change);
        }

        Show();
        _ = KeepAndSend(change);
    }

    async Task KeepAndSend(UnsavedSnapshotChange change)
    {
        if (await KeepInBrowser(change))
        {
            await ClearInBrowser(change.Corrected);
        }
        else if (!_hasWarnedAboutBrowser)
        {
            _hasWarnedAboutBrowser = true;
            _notifier.Warn(This_device_could_not_keep_a_copy_Do_not_close_the_page_until_it_is_saved_string);
        }

        RequestSend();
    }

    /// <summary>Sends in the background. At most one send runs and one waits, however many changes are made meanwhile.</summary>
    void RequestSend()
    {
        lock (_state)
        {
            if (_isSendWaiting || _isDisposed)
            {
                return;
            }

            _isSendWaiting = true;
        }

        _ = Send();
    }

    async Task Send()
    {
        await _server.WaitAsync();
        try
        {
            lock (_state)
            {
                _isSendWaiting = false;
            }

            if (!await TrySendAll())
            {
                ScheduleRetry();
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Sending unsaved snapshots stopped.");
            ScheduleRetry();
        }
        finally
        {
            _server.Release();
        }
    }

    async Task<bool> TrySendAll()
    {
        await ResolveUser();
        while (NextToSend() is { } change)
        {
            if (!await TrySend(change))
            {
                return false;
            }
        }

        bool isStale;
        lock (_state)
        {
            isStale = _isStoredStale || _unsaved.Any(x => x.UserIdentifier == null);
        }

        if (isStale)
        {
            await ReadStored();
        }

        lock (_state)
        {
            return !_isStoredStale && _unsaved.All(x => x.UserIdentifier != null);
        }
    }

    UnsavedSnapshotChange? NextToSend()
    {
        lock (_state)
        {
            return _unsaved.FirstOrDefault(x =>
                !x.IsRefused && x.UserIdentifier != null && x.UserIdentifier == _userIdentifier
            );
        }
    }

    /// <summary>Returns false when the change should be sent again later.</summary>
    async Task<bool> TrySend(UnsavedSnapshotChange change)
    {
        await KeepInBrowser(change);

        SnapshotSaveResultModel? saved = null;
        SnapshotModel? remaining = null;
        try
        {
            using var timeout = new CancellationTokenSource(REQUEST_TIMEOUT);
            if (change.Save != null)
            {
                saved = await _sessions.SaveSnapshot(change.EventId, change.Save, timeout.Token);
            }
            else if (change.Removal != null)
            {
                remaining = await _sessions.RemoveSnapshot(change.EventId, change.Removal, timeout.Token);
            }
            else
            {
                await _sessions.AppendSent(change.EventId, change.Sent!, timeout.Token);
            }
        }
        catch (Exception exception) when (IsRefusal(exception))
        {
            _logger.LogWarning(exception, "The server refused an unsaved snapshot change.");
            change.IsRefused = true;
            _notifier.Error(
                string.Format(The_server_refused_to_save__It_is_kept_on_this_device_string, Describe(change))
            );
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "An unsaved snapshot change could not be sent. It is sent again later.");
            return false;
        }

        // A change that was refused before this one was made on top of it would undo it.
        var corrected =
            change.Save == null
                ? []
                : TakeRefused(change.EventId, change.Save.Snapshot.Number, change.Save.ReplacedTimestamp);
        lock (_state)
        {
            _unsaved.Remove(change);
            if (change.EventId == _eventId)
            {
                Confirm(change, saved, remaining);
            }
        }

        await ClearInBrowser([.. corrected, .. change.Corrected, change]);
        Show();

        if (saved?.DiscardedTimestamp != null)
        {
            _notifier.Warn(
                string.Format(
                    Number__was_captured_twice_at__and__The_earlier_time_is_kept_string,
                    saved.Stored.Number,
                    saved.Stored.Timestamp,
                    saved.DiscardedTimestamp
                )
            );
        }

        return true;
    }

    /// <summary>Puts a confirmed change in the stored list, with what the server answered where that differs.</summary>
    void Confirm(UnsavedSnapshotChange change, SnapshotSaveResultModel? saved, SnapshotModel? remaining)
    {
        change.ApplyTo(_stored);
        if ((saved?.Stored ?? remaining) is not { } answer)
        {
            return;
        }

        _stored.SnapshotSelections = _stored.SnapshotSelections.Any(x => x.Number == answer.Number)
            ? _stored.SnapshotSelections.Select(x => x.Number == answer.Number ? answer : x).ToArray()
            : [.. _stored.SnapshotSelections, answer];
    }

    /// <summary>A refused request gets the same answer again. A lost connection, a lost sign-in or a busy server does not.</summary>
    static bool IsRefusal(Exception exception)
    {
        return exception is DomainException or RequestRejectedException or RefusedException { StatusCode: not 408 };
    }

    static string Describe(UnsavedSnapshotChange change)
    {
        var numbers =
            change.Sent?.Group.Entries.Select(x => x.Number)
            ?? [change.Save?.Snapshot.Number ?? change.Removal!.Number];
        return string.Join(", ", numbers.Select(x => $"#{x}"));
    }

    int GetLoadedEvent()
    {
        lock (_state)
        {
            GuardHelper.ThrowIfDefault(_eventId, "Cannot change snapshots before selecting an event.");
            return _eventId.Value;
        }
    }

    /// <summary>Takes out the refused changes that led to the time the person saw, the latest one first.</summary>
    List<UnsavedSnapshotChange> TakeRefused(int eventId, int number, string? seen)
    {
        var taken = new List<UnsavedSnapshotChange>();
        lock (_state)
        {
            while (
                _unsaved.LastOrDefault(x =>
                    x.IsRefused
                    && x.EventId == eventId
                    && x.UserIdentifier == _userIdentifier
                    && x.Save?.Snapshot.Number == number
                    && x.Save.Snapshot.Timestamp == seen
                )
                    is { } refused
            )
            {
                _unsaved.Remove(refused);
                taken.Add(refused);
                seen = refused.Save!.ReplacedTimestamp;
            }
        }

        return taken;
    }

    /// <summary>The time the server knows: the one the person saw, or the one before the refused changes.</summary>
    static string? GetTimeBefore(List<UnsavedSnapshotChange> refused, Timestamp? seen)
    {
        return refused.Count == 0 ? seen?.ToString() : refused[^1].Save!.ReplacedTimestamp;
    }

    async Task ClearInBrowser(IReadOnlyList<UnsavedSnapshotChange> changes)
    {
        foreach (var change in changes)
        {
            await _browser.Clear(BrowserKey(change));
        }
    }

    async Task ReadStored()
    {
        string? userIdentifier;
        int? eventId;
        lock (_state)
        {
            userIdentifier = _userIdentifier;
            eventId = _eventId;
            if (eventId == null || userIdentifier == null)
            {
                _isStoredStale = false;
                return;
            }
        }

        try
        {
            var session = await _sessions
                .ReadByUserIdentifier(userIdentifier, eventId.Value)
                .WaitAsync(REQUEST_TIMEOUT);
            lock (_state)
            {
                if (_eventId == eventId)
                {
                    _stored = session?.State?.Copy() ?? new NoTimingUserSessionStateModel();
                    _isStoredStale = false;
                }
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "The stored snapshots could not be read. They are read again later.");
        }

        Show();
    }

    /// <summary>
    /// Finds out who is signed in, and remembers it on the device. Without that, a page that opens while the server can't be
    /// reached wouldn't know whose unsaved changes to show.
    /// </summary>
    async Task ResolveUser()
    {
        string? userIdentifier;
        try
        {
            var user = (await _authentication.GetAuthenticationStateAsync()).User;
            userIdentifier =
                user.Identity?.IsAuthenticated == true ? NUserClaimsHelper.ResolveUserIdentifier(user) : null;
            if (userIdentifier != null && userIdentifier != _userIdentifier)
            {
                await _browser.Write(USER_KEY, userIdentifier);
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "The signed-in person could not be read, so the last one is used.");
            userIdentifier = _userIdentifier ?? await _browser.Read(USER_KEY);
        }

        lock (_state)
        {
            _userIdentifier = userIdentifier;
            if (userIdentifier == null)
            {
                return;
            }

            foreach (var change in _unsaved.Where(x => x.UserIdentifier == null))
            {
                change.SetUser(userIdentifier);
            }
        }
    }

    async Task<bool> KeepInBrowser(UnsavedSnapshotChange change)
    {
        if (change.IsInBrowser)
        {
            return true;
        }

        if (change.UserIdentifier == null)
        {
            return false;
        }

        change.IsInBrowser = await _browser.Write(BrowserKey(change), change.ToJson());
        return change.IsInBrowser;
    }

    async Task RestoreFromBrowser(int eventId)
    {
        if (_userIdentifier == null)
        {
            return;
        }

        foreach (var key in await _browser.ReadKeys($"{CHANGE_KEY}.{_userIdentifier}.{eventId}."))
        {
            if (await ReadChange(key) is not { } change)
            {
                continue;
            }

            change.IsInBrowser = true;
            lock (_state)
            {
                if (_unsaved.All(x => x.Id != change.Id))
                {
                    _unsaved.Add(change);
                }
            }
        }

        lock (_state)
        {
            _unsaved.Sort((x, y) => string.CompareOrdinal(x.Id, y.Id));
            if (_unsaved.Count > 0)
            {
                // New changes sort after the restored ones even if the device's clock was set back meanwhile.
                var ticks = long.Parse(_unsaved[^1].Id.Split('-')[0], CultureInfo.InvariantCulture);
                _lastChangeTicks = Math.Max(_lastChangeTicks, ticks);
            }
        }
    }

    async Task<UnsavedSnapshotChange?> ReadChange(string key)
    {
        try
        {
            return (await _browser.Read(key))?.FromJson<UnsavedSnapshotChange>();
        }
        catch (Exception exception)
        {
            // It is left in the browser, and it must not hide the changes that can be read.
            _logger.LogError(exception, "An unsaved snapshot change in this browser could not be read.");
            return null;
        }
    }

    /// <summary>Works out the lists from the stored one and the unsaved changes, and tells the page.</summary>
    void Show()
    {
        lock (_state)
        {
            var changes = _unsaved.Where(x => x.EventId == _eventId && x.UserIdentifier == _userIdentifier).ToList();
            var shown = new NoTimingUserSessionStateModel
            {
                SnapshotHistory = _stored.SnapshotHistory,
                SnapshotSelections = _stored.SnapshotSelections,
            };
            foreach (var change in changes)
            {
                change.ApplyTo(shown);
            }

            // A group keeps its identity while it is shown, because the page tells groups apart by their id.
            _groups = shown.SnapshotHistory.ToDictionary(
                x => x,
                x => _groups.TryGetValue(x, out var group) ? group : x.MapToDomain()
            );
            Selections = shown.GetSnapshotSelections();
            History = shown.SnapshotHistory.Select(x => _groups[x]).ToArray();
            UnsavedCount = Selections.Count(x =>
                x.Timestamp != null
                && changes.Any(change =>
                    change.Save?.Snapshot is { Timestamp: not null } saved && saved.Number == x.Number
                )
            );
        }

        _changed.Emit();
    }

    void ScheduleRetry()
    {
        lock (_state)
        {
            if (_isDisposed)
            {
                return;
            }

            _retry?.Dispose();
            _retry = _time.CreateTimer(_ => RequestSend(), null, RETRY_INTERVAL, Timeout.InfiniteTimeSpan);
        }
    }

    string NextChangeId()
    {
        _lastChangeTicks = Math.Max(_lastChangeTicks + 1, _time.GetUtcNow().UtcTicks);
        return string.Create(CultureInfo.InvariantCulture, $"{_lastChangeTicks:D19}-{Guid.NewGuid():N}");
    }

    static string BrowserKey(UnsavedSnapshotChange change)
    {
        return $"{CHANGE_KEY}.{change.UserIdentifier}.{change.EventId}.{change.Id}";
    }
}
