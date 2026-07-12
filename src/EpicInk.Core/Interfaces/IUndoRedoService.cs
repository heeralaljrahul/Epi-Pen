namespace EpicInk.Core.Interfaces;

/// <summary>
/// A reversible operation in the annotation history (command pattern).
/// </summary>
public interface IUndoableCommand
{
    /// <summary>Human-readable name, useful for logging/diagnostics.</summary>
    string Description { get; }

    /// <summary>Applies the operation.</summary>
    void Execute();

    /// <summary>Reverts the operation.</summary>
    void Undo();
}

/// <summary>
/// Linear undo/redo history built on <see cref="IUndoableCommand"/>.
/// </summary>
public interface IUndoRedoService
{
    bool CanUndo { get; }

    bool CanRedo { get; }

    /// <summary>Maximum history depth; 0 means unlimited.</summary>
    int MaxHistoryDepth { get; set; }

    /// <summary>Raised whenever <see cref="CanUndo"/>/<see cref="CanRedo"/> may have changed.</summary>
    event Action? StateChanged;

    /// <summary>Executes a command and records it; clears the redo stack.</summary>
    void Execute(IUndoableCommand command);

    /// <summary>Undoes the most recent command, if any.</summary>
    void Undo();

    /// <summary>Redoes the most recently undone command, if any.</summary>
    void Redo();

    /// <summary>Drops the entire history without touching the document.</summary>
    void Reset();
}
