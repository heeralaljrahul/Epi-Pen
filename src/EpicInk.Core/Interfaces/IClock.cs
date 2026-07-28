namespace EpicInk.Core.Interfaces;

/// <summary>
/// Time abstraction so fade behavior is deterministic under test.
/// </summary>
public interface IClock
{
    DateTime UtcNow { get; }
}
