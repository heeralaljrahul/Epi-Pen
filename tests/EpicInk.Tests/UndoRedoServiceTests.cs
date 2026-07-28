using EpicInk.Core.Interfaces;
using EpicInk.Core.Services;
using Xunit;

namespace EpicInk.Tests;

public sealed class UndoRedoServiceTests
{
    private sealed class CountingCommand : IUndoableCommand
    {
        public int ExecuteCount { get; private set; }

        public int UndoCount { get; private set; }

        public string Description => "Counting";

        public void Execute() => ExecuteCount++;

        public void Undo() => UndoCount++;
    }

    [Fact]
    public void Execute_RunsCommandAndEnablesUndo()
    {
        var service = new UndoRedoService();
        var command = new CountingCommand();

        service.Execute(command);

        Assert.Equal(1, command.ExecuteCount);
        Assert.True(service.CanUndo);
        Assert.False(service.CanRedo);
    }

    [Fact]
    public void Undo_RevertsAndEnablesRedo()
    {
        var service = new UndoRedoService();
        var command = new CountingCommand();
        service.Execute(command);

        service.Undo();

        Assert.Equal(1, command.UndoCount);
        Assert.False(service.CanUndo);
        Assert.True(service.CanRedo);
    }

    [Fact]
    public void Redo_ReexecutesCommand()
    {
        var service = new UndoRedoService();
        var command = new CountingCommand();
        service.Execute(command);
        service.Undo();

        service.Redo();

        Assert.Equal(2, command.ExecuteCount);
        Assert.True(service.CanUndo);
        Assert.False(service.CanRedo);
    }

    [Fact]
    public void Execute_ClearsRedoStack()
    {
        var service = new UndoRedoService();
        service.Execute(new CountingCommand());
        service.Undo();

        service.Execute(new CountingCommand());

        Assert.False(service.CanRedo);
    }

    [Fact]
    public void MaxHistoryDepth_DropsOldestEntries()
    {
        var service = new UndoRedoService { MaxHistoryDepth = 2 };
        service.Execute(new CountingCommand());
        service.Execute(new CountingCommand());
        service.Execute(new CountingCommand());

        service.Undo();
        service.Undo();

        // Only two entries were retained.
        Assert.False(service.CanUndo);
    }

    [Fact]
    public void UndoRedo_OnEmptyHistory_DoesNothing()
    {
        var service = new UndoRedoService();

        service.Undo();
        service.Redo();

        Assert.False(service.CanUndo);
        Assert.False(service.CanRedo);
    }

    [Fact]
    public void StateChanged_IsRaisedOnExecuteUndoRedo()
    {
        var service = new UndoRedoService();
        int raised = 0;
        service.StateChanged += () => raised++;

        service.Execute(new CountingCommand());
        service.Undo();
        service.Redo();

        Assert.Equal(3, raised);
    }
}
