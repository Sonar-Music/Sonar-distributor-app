using System.Windows;
using System.Windows.Controls;
using SonarDistributorApp.Models.DTOs;
using SonarDistributorApp.ViewModels;

namespace SonarDistributorApp.Views;

public partial class LinkDownloadDialog : Window
{
    public LinkDownloadDialog(LinkDownloadViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        
        // Subscribe to download completion event
        viewModel.DownloadCompleted += (sender, e) =>
        {
            DialogResult = true;
            Close();
        };
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void CheckBox_Click(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox checkBox && checkBox.Tag is FoundTrackDTO track && DataContext is LinkDownloadViewModel viewModel)
        {
            viewModel.ToggleTrackSelectionCommand.Execute(track);
        }
    }
}

