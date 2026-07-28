using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;

namespace EpicInk.Core.Services.Commands;

/// <summary>
/// Clears the whole screen; undo restores the snapshot taken at execute time.
/// </summary>
public sealed class ClearAnnotationsCommand(IAnnotationService service) : IUndoableCommand
{
    private AnnotationBase[] _snapshot = [];

    /// <inheritdoc />
    public string Description => "Clear screen";

    /// <inheritdoc />
    public void Execute()
    {
        _snapshot = [.. service.Annotations];
        service.Clear();
    }

    /// <inheritdoc />
    public void Undo()
    {
        foreach (AnnotationBase annotation in _snapshot)
        {
            service.Add(annotation);
        }
    }
}
