using EpicInk.Core.Interfaces;

namespace EpicInk.Core.Services;

/// <summary>
/// Linear command history. Memory stays bounded through
/// <see cref="MaxHistoryDepth"/>: when the limit is exceeded the oldest entry
/// is dropped, releasing the annotations it references.
/// </summary>
public sealed class UndoRedoService : IUndoRedoService
{
    private readonly List<IUndoableCommand> _undo = [];
    private readonly List<IUndoableCommand> _redo = [];

    /// <inheritdoc />
    public bool CanUndo => _undo.Count > 0;

    /// <inheritdoc />
    public bool CanRedo => _redo.Count > 0;

    /// <inheritdoc />
    public int MaxHistoryDepth { get; set; } = 200;

    /// <inheritdoc />
    public event Action? StateChanged;

    /// <inheritdoc />
    public void Execute(IUndoableCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        command.Execute();
        _undo.Add(command);
        _redo.Clear();

        if (MaxHistoryDepth > 0 && _undo.Count > MaxHistoryDepth)
        {
            _undo.RemoveAt(0);
        }

        StateChanged?.Invoke();
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (_undo.Count == 0)
        {
            return;
        }

        IUndoableCommand command = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        command.Undo();
        _redo.Add(command);
        StateChanged?.Invoke();
    }

    /// <inheritdoc />
    public void Redo()
    {
        if (_redo.Count == 0)
        {
            return;
        }

        IUndoableCommand command = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        command.Execute();
        _undo.Add(command);
        StateChanged?.Invoke();
    }

    /// <inheritdoc />
    public void Reset()
    {
        _undo.Clear();
        _redo.Clear();
        StateChanged?.Invoke();
    }
}
