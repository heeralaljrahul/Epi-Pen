using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;

namespace EpicInk.Core.Services.Commands;

/// <summary>
/// Removes one or more annotations (eraser gesture); undo restores them.
/// Restored annotations are appended, so their z-order may change — an accepted
/// trade-off that keeps the command allocation-free.
/// </summary>
public sealed class RemoveAnnotationsCommand : IUndoableCommand
{
    private readonly IAnnotationService _service;
    private readonly IReadOnlyList<AnnotationBase> _annotations;

    public RemoveAnnotationsCommand(IAnnotationService service, IReadOnlyList<AnnotationBase> annotations)
    {
        ArgumentNullException.ThrowIfNull(annotations);
        _service = service;
        _annotations = annotations;
    }

    /// <inheritdoc />
    public string Description => $"Erase {_annotations.Count} annotation(s)";

    /// <inheritdoc />
    public void Execute()
    {
        foreach (AnnotationBase annotation in _annotations)
        {
            _service.Remove(annotation);
        }
    }

    /// <inheritdoc />
    public void Undo()
    {
        foreach (AnnotationBase annotation in _annotations)
        {
            _service.Add(annotation);
        }
    }
}
