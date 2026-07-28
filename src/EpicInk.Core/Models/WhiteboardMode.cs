namespace EpicInk.Core.Models;

/// <summary>
/// Full-screen board backdrop behind the annotations.
/// </summary>
public enum WhiteboardMode
{
    /// <summary>Transparent overlay: annotate on top of the live desktop.</summary>
    Off,

    /// <summary>Opaque white canvas.</summary>
    White,

    /// <summary>Opaque black canvas.</summary>
    Black,
}
