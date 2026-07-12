using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;

namespace EpicInk.Core.Services.Commands;

/// <summary>
/// Adds a single annotation; undo removes it again.
/// </summary>
public sealed class AddAnnotationCommand(IAnnotationService service, AnnotationBase annotation) : IUndoableCommand
{
    /// <inheritdoc />
    public string Description => $"Add {annotation.GetType().Name}";

    /// <inheritdoc />
    public void Execute() => service.Add(annotation);

    /// <inheritdoc />
    public void Undo() => service.Remove(annotation);
}
