using System.Windows;
using SonarDistributorApp.ViewModels;

namespace SonarDistributorApp.Views;

public partial class TrackEditDialog : Window
{
    public TrackEditDialog(TrackEditViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.RequestClose += () => this.Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }
}

