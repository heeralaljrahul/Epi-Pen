using EpicInk.Core.Interfaces;

namespace EpicInk.Core.Services;

/// <summary>Production clock backed by <see cref="DateTime.UtcNow"/>.</summary>
public sealed class SystemClock : IClock
{
    /// <inheritdoc />
    public DateTime UtcNow => DateTime.UtcNow;
}
