namespace NoTiming.IntegrationTests.Drivers;

/// <summary>A clock the test moves forward, so the judge's time is the test's time.</summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    // GetLocalNow converts from UTC, so the clock always holds a UTC instant.
    DateTimeOffset _now;

    public ManualTimeProvider(DateTimeOffset now)
    {
        _now = now.ToUniversalTime();
    }

    public void Set(DateTimeOffset now)
    {
        _now = now.ToUniversalTime();
    }

    /// <summary>Moves the clock forward to <paramref name="now"/>. A clock never goes back.</summary>
    public void AdvanceTo(DateTimeOffset now)
    {
        var utc = now.ToUniversalTime();
        if (utc > _now)
        {
            _now = utc;
        }
    }

    public override DateTimeOffset GetUtcNow()
    {
        return _now;
    }
}
