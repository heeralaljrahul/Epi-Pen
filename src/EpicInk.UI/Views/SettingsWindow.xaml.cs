using System.Windows;
using EpicInk.UI.ViewModels;

namespace EpicInk.UI.Views;

/// <summary>
/// Settings dialog; all behavior lives in <see cref="SettingsViewModel"/>.
/// </summary>
public partial class SettingsWindow : Window
{
    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.CloseRequested += saved =>
        {
            DialogResult = saved;
            Close();
        };
    }
}
