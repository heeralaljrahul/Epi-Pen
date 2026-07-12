using EpicInk.Core.Models;
using EpicInk.Core.Services;
using EpicInk.Core.Services.Commands;
using Xunit;

namespace EpicInk.Tests;

public sealed class AnnotationServiceTests
{
    private static Stroke MakeStroke(params (double X, double Y)[] points)
    {
        var stroke = new Stroke { Tool = ToolType.Pen, Thickness = 4 };
        foreach ((double x, double y) in points)
        {
            stroke.AddPoint(new StrokePoint(x, y));
        }

        return stroke;
    }

    [Fact]
    public void Add_RaisesEventAndStoresAnnotation()
    {
        var service = new AnnotationService();
        AnnotationBase? added = null;
        service.AnnotationAdded += a => added = a;
        Stroke stroke = MakeStroke((0, 0), (10, 10));

        service.Add(stroke);

        Assert.Single(service.Annotations);
        Assert.Same(stroke, added);
    }

    [Fact]
    public void Remove_RaisesEventAndReturnsFalseWhenMissing()
    {
        var service = new AnnotationService();
        Stroke stroke = MakeStroke((0, 0), (10, 10));
        service.Add(stroke);
        AnnotationBase? removed = null;
        service.AnnotationRemoved += a => removed = a;

        Assert.True(service.Remove(stroke));
        Assert.Same(stroke, removed);
        Assert.False(service.Remove(stroke));
        Assert.Empty(service.Annotations);
    }

    [Fact]
    public void Clear_RemovesEverythingAndRaisesOnce()
    {
        var service = new AnnotationService();
        service.Add(MakeStroke((0, 0), (10, 10)));
        service.Add(MakeStroke((20, 20), (30, 30)));
        int cleared = 0;
        service.Cleared += () => cleared++;

        service.Clear();
        service.Clear(); // No-op on empty document.

        Assert.Empty(service.Annotations);
        Assert.Equal(1, cleared);
    }

    [Fact]
    public void HitTest_FindsStrokeNearPoint()
    {
        var service = new AnnotationService();
        Stroke near = MakeStroke((0, 0), (100, 0));
        Stroke far = MakeStroke((0, 500), (100, 500));
        service.Add(near);
        service.Add(far);

        IReadOnlyList<AnnotationBase> hits = service.HitTest(new PointD(50, 3), radius: 5);

        Assert.Single(hits);
        Assert.Same(near, hits[0]);
    }

    [Fact]
    public void HitTest_RectangleOutlineOnly()
    {
        var service = new AnnotationService();
        var rect = new Stroke { Tool = ToolType.Rectangle, Thickness = 2 };
        rect.AddPoint(new StrokePoint(0, 0));
        rect.SetShapeEndPoint(new StrokePoint(100, 100));
        service.Add(rect);

        // On the border: hit. In the middle of the (unfilled) rectangle: miss.
        Assert.Single(service.HitTest(new PointD(0, 50), radius: 3));
        Assert.Empty(service.HitTest(new PointD(50, 50), radius: 3));
    }

    [Fact]
    public void ClearCommand_UndoRestoresSnapshot()
    {
        var service = new AnnotationService();
        var undoRedo = new UndoRedoService();
        service.Add(MakeStroke((0, 0), (10, 10)));
        service.Add(MakeStroke((20, 20), (30, 30)));

        undoRedo.Execute(new ClearAnnotationsCommand(service));
        Assert.Empty(service.Annotations);

        undoRedo.Undo();
        Assert.Equal(2, service.Annotations.Count);
    }

    [Fact]
    public void AddCommand_UndoRemovesAnnotation()
    {
        var service = new AnnotationService();
        var undoRedo = new UndoRedoService();
        Stroke stroke = MakeStroke((0, 0), (10, 10));

        undoRedo.Execute(new AddAnnotationCommand(service, stroke));
        Assert.Single(service.Annotations);

        undoRedo.Undo();
        Assert.Empty(service.Annotations);

        undoRedo.Redo();
        Assert.Single(service.Annotations);
    }

    [Fact]
    public void RemoveCommand_IsIdempotentOnExecute()
    {
        var service = new AnnotationService();
        var undoRedo = new UndoRedoService();
        Stroke stroke = MakeStroke((0, 0), (10, 10));
        service.Add(stroke);

        // Simulates the eraser flow: the annotation is removed during the
        // gesture, then the command is recorded.
        service.Remove(stroke);
        undoRedo.Execute(new RemoveAnnotationsCommand(service, [stroke]));

        Assert.Empty(service.Annotations);
        undoRedo.Undo();
        Assert.Single(service.Annotations);
        undoRedo.Redo();
        Assert.Empty(service.Annotations);
    }
}
