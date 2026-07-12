namespace EpicInk.Core.Models;

/// <summary>
/// How long freshly drawn ink is held on screen before it fades out.
/// </summary>
public enum FadeMode
{
    /// <summary>Ink never fades.</summary>
    Disabled,

    /// <summary>Held for 5 seconds.</summary>
    Short,

    /// <summary>Held for 15 seconds.</summary>
    Medium,

    /// <summary>Held for 30 seconds.</summary>
    Long,

    /// <summary>Held for 60 seconds.</summary>
    VeryLong,
}

/// <summary>
/// Helpers for translating a <see cref="FadeMode"/> into a concrete duration.
/// </summary>
public static class FadeModeExtensions
{
    /// <summary>
    /// Returns how long ink is held at full opacity before fading,
    /// or <c>null</c> when the mode is <see cref="FadeMode.Disabled"/>.
    /// </summary>
    public static TimeSpan? GetHoldDuration(this FadeMode mode) => mode switch
    {
        FadeMode.Short => TimeSpan.FromSeconds(5),
        FadeMode.Medium => TimeSpan.FromSeconds(15),
        FadeMode.Long => TimeSpan.FromSeconds(30),
        FadeMode.VeryLong => TimeSpan.FromSeconds(60),
        _ => null,
    };
}
