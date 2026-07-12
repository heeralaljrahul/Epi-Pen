using EpicInk.Core.Interfaces;

namespace EpicInk.Tests.TestDoubles;

/// <summary>A controllable clock for deterministic fade tests.</summary>
public sealed class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    public void Advance(TimeSpan delta) => UtcNow += delta;
}
