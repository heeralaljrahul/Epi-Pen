using System.Windows;

namespace EpicInk.UI.Services;

/// <summary>
/// Thin abstraction over message boxes so view-models remain unit-testable.
/// </summary>
public interface IDialogService
{
    /// <summary>Shows a Yes/No confirmation; returns <c>true</c> when confirmed.</summary>
    bool Confirm(string title, string message);

    /// <summary>Shows an informational message.</summary>
    void ShowMessage(string title, string message);
}

/// <inheritdoc cref="IDialogService"/>
public sealed class DialogService : IDialogService
{
    /// <inheritdoc />
    public bool Confirm(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    /// <inheritdoc />
    public void ShowMessage(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
}
