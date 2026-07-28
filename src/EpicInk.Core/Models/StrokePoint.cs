namespace EpicInk.Core.Models;

/// <summary>
/// A single sample of a freehand stroke. Stored as a compact struct to keep
/// per-point allocation and memory overhead minimal.
/// </summary>
/// <param name="X">Horizontal position in device-independent pixels.</param>
/// <param name="Y">Vertical position in device-independent pixels.</param>
/// <param name="Pressure">
/// Stylus pressure in the range [0, 1]; <c>1</c> for mouse input. The rendering
/// pipeline is pressure-ready even though mouse input always reports 1.
/// </param>
public readonly record struct StrokePoint(double X, double Y, float Pressure = 1f)
{
    /// <summary>The position as a <see cref="PointD"/>.</summary>
    public PointD Position => new(X, Y);
}
