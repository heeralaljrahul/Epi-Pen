using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EpicInk.Core.Models;
using EpicInk.UI.Rendering;
using Microsoft.Win32.SafeHandles;

namespace EpicInk.UI.Services;

/// <summary>
/// Provides mouse cursors that look like the active tool (Epic Pen behavior):
/// the pen tool shows a pencil tinted with the current ink color, the
/// highlighter a marker, the eraser an eraser.
/// </summary>
public interface IToolCursorFactory
{
    /// <summary>Returns the cursor for a tool; falls back to standard cursors for non-drawing tools.</summary>
    Cursor GetCursor(ToolType tool, string colorHex);
}

/// <inheritdoc cref="IToolCursorFactory"/>
public sealed class ToolCursorFactory : IToolCursorFactory
{
    private const int CursorSize = 32;

    private readonly Dictionary<(ToolType Tool, string Color), Cursor> _cache = [];

    /// <inheritdoc />
    public Cursor GetCursor(ToolType tool, string colorHex) => tool switch
    {
        ToolType.Cursor => Cursors.Arrow,
        ToolType.Text => Cursors.IBeam,
        ToolType.Line or ToolType.Rectangle or ToolType.Ellipse or ToolType.Arrow => Cursors.Cross,
        _ => GetOrCreate(tool, colorHex),
    };

    private Cursor GetOrCreate(ToolType tool, string colorHex)
    {
        // The eraser is not tinted, so all colors share one cached cursor.
        string colorKey = tool == ToolType.Eraser ? string.Empty : colorHex;
        if (_cache.TryGetValue((tool, colorKey), out Cursor? cached))
        {
            return cached;
        }

        Cursor cursor;
        try
        {
            cursor = CreateToolCursor(tool, colorHex);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or ResourceReferenceKeyNotFoundException)
        {
            // A cursor is cosmetic; never let it break input handling.
            cursor = Cursors.Cross;
        }

        _cache[(tool, colorKey)] = cursor;
        return cursor;
    }

    private static Cursor CreateToolCursor(ToolType tool, string colorHex)
    {
        (string iconKey, int hotspotX, int hotspotY) = tool switch
        {
            ToolType.Highlighter => ("Icon.Highlighter", 3, 26),
            ToolType.Eraser => ("Icon.Eraser", 16, 16),
            _ => ("Icon.Pen", 5, 26),
        };

        var geometry = (Geometry)Application.Current.FindResource(iconKey);
        Brush fill = tool == ToolType.Eraser
            ? AnnotationRenderer.GetBrush("#FF3C3C3C")
            : AnnotationRenderer.GetBrush(colorHex);

        var visual = new DrawingVisual();
        using (DrawingContext context = visual.RenderOpen())
        {
            // Scale the 24x24 icon grid into the 32px cursor with a small inset.
            context.PushTransform(new TranslateTransform(2, 2));
            context.PushTransform(new ScaleTransform(28.0 / 24, 28.0 / 24));

            // White halo behind the glyph keeps it visible on any background.
            var halo = new Pen(Brushes.White, 2.5) { LineJoin = PenLineJoin.Round };
            halo.Freeze();
            context.DrawGeometry(null, halo, geometry);
            context.DrawGeometry(fill, null, geometry);

            context.Pop();
            context.Pop();
        }

        var bitmap = new RenderTargetBitmap(CursorSize, CursorSize, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        stream.Position = 0;

        using var gdiBitmap = new System.Drawing.Bitmap(stream);
        return CreateCursorFromBitmap(gdiBitmap, hotspotX, hotspotY);
    }

    /// <summary>
    /// Converts an ARGB bitmap into an HCURSOR with the given hotspot. Goes
    /// through GetHicon/GetIconInfo/CreateIconIndirect, which preserves the
    /// alpha channel.
    /// </summary>
    private static Cursor CreateCursorFromBitmap(System.Drawing.Bitmap bitmap, int hotspotX, int hotspotY)
    {
        nint hIcon = bitmap.GetHicon();
        try
        {
            if (!NativeCursor.GetIconInfo(hIcon, out NativeCursor.ICONINFO info))
            {
                throw new System.ComponentModel.Win32Exception();
            }

            try
            {
                info.fIcon = false; // false = cursor (enables the hotspot).
                info.xHotspot = hotspotX;
                info.yHotspot = hotspotY;

                nint hCursor = NativeCursor.CreateIconIndirect(ref info);
                if (hCursor == 0)
                {
                    throw new System.ComponentModel.Win32Exception();
                }

                return CursorInteropHelper.Create(new SafeCursorHandle(hCursor));
            }
            finally
            {
                // GetIconInfo hands out copies of the bitmaps; release them.
                NativeCursor.DeleteObject(info.hbmColor);
                NativeCursor.DeleteObject(info.hbmMask);
            }
        }
        finally
        {
            NativeCursor.DestroyIcon(hIcon);
        }
    }

    private sealed class SafeCursorHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public SafeCursorHandle(nint handle)
            : base(ownsHandle: true)
        {
            SetHandle(handle);
        }

        protected override bool ReleaseHandle() => NativeCursor.DestroyIcon(handle);
    }

    /// <summary>
    /// Cursor-creation interop lives here (not in Infrastructure) because it is
    /// glued to WPF's <see cref="CursorInteropHelper"/> from PresentationCore.
    /// </summary>
    private static class NativeCursor
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct ICONINFO
        {
            [MarshalAs(UnmanagedType.Bool)]
            public bool fIcon;
            public int xHotspot;
            public int yHotspot;
            public nint hbmMask;
            public nint hbmColor;
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetIconInfo(nint hIcon, out ICONINFO pIconInfo);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern nint CreateIconIndirect(ref ICONINFO piconinfo);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyIcon(nint hIcon);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DeleteObject(nint hObject);
    }
}
