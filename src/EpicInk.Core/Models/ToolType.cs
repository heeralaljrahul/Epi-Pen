namespace EpicInk.Core.Models;

/// <summary>
/// The drawing/interaction tools offered by EpicInk.
/// </summary>
public enum ToolType
{
    /// <summary>Standard cursor; the overlay becomes click-through.</summary>
    Cursor,

    /// <summary>Freehand ink stroke.</summary>
    Pen,

    /// <summary>Semi-transparent wide freehand stroke.</summary>
    Highlighter,

    /// <summary>Click-to-place editable text.</summary>
    Text,

    /// <summary>Straight line between two points.</summary>
    Line,

    /// <summary>Axis-aligned rectangle outline.</summary>
    Rectangle,

    /// <summary>Ellipse outline.</summary>
    Ellipse,

    /// <summary>Line with an arrow head at the end point.</summary>
    Arrow,

    /// <summary>Removes whole strokes under the pointer.</summary>
    Eraser,
}
