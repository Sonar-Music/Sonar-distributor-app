using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SonarDistributorApp.Models.DTOs;
using SonarDistributorApp.Services;
using SonarDistributorApp.ViewModels;

namespace SonarDistributorApp.Views;

public partial class AlbumDetailsView : UserControl
{
    private MusicFinderService? _musicFinderService;
    private MusicDownloadService? _musicDownloadService;
    private AlbumService? _albumService;
    private FfmpegService? _ffmpegService;
    private TrackService? _trackService;
    private UserService? _userService;

    public AlbumDetailsView()
    {
        InitializeComponent();
        Loaded += AlbumDetailsView_Loaded;
    }

    public void SetServices(MusicFinderService musicFinderService, MusicDownloadService musicDownloadService, AlbumService albumService, TrackService trackService, FfmpegService ffmpegService, UserService userService)
    {
        _musicFinderService = musicFinderService;
        _musicDownloadService = musicDownloadService;
        _albumService = albumService;
        _trackService = trackService;
        _ffmpegService = ffmpegService;
        _userService = userService;
    }

    private void AlbumDetailsView_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is AlbumDetailsViewModel viewModel)
        {
            viewModel.LoadTracksCommand.ExecuteAsync(null);
            viewModel.TrackUpdated += ViewModel_TrackUpdated;
        }
    }

    private void ViewModel_TrackUpdated(TrackDTO track)
    {
        if (_trackService == null)
        {
            MessageBox.Show("Сервисы не инициализированы", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        if (_userService == null)
        {
            MessageBox.Show("Сервисы не инициализированы", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var editViewModel = new TrackEditViewModel(_trackService, _userService, track);
        editViewModel.TrackUpdated += (updatedTrack) =>
        {
            if (DataContext is AlbumDetailsViewModel albumViewModel)
            {
                // Refresh tracks after update
                albumViewModel.LoadTracksCommand.ExecuteAsync(null);
            }
        };

        var dialog = new TrackEditDialog(editViewModel)
        {
            Owner = Window.GetWindow(this)
        };

        dialog.ShowDialog();
    }

    private void SelectCoverButton_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Filter = "Image files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png|All files (*.*)|*.*",
            Title = "Выберите новую обложку"
        };

        if (openFileDialog.ShowDialog() == true)
        {
            CoverPathTextBox.Text = openFileDialog.FileName;
            if (DataContext is AlbumDetailsViewModel viewModel)
            {
                viewModel.UpdateCoverCommand.Execute(openFileDialog.FileName);
            }
        }
    }

    private void AddTrackByLinkButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is AlbumDetailsViewModel viewModel)
        {
            if (_musicFinderService == null || _musicDownloadService == null || _albumService == null || _ffmpegService == null)
            {
                MessageBox.Show("Сервисы не инициализированы", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var linkViewModel = new LinkDownloadViewModel(_musicFinderService, _musicDownloadService, _albumService, _ffmpegService, viewModel.Album.Id);
            var dialog = new LinkDownloadDialog(linkViewModel)
            {
                Owner = Window.GetWindow(this)
            };

            dialog.ShowDialog();
            
            // Refresh tracks after adding
            if (dialog.DialogResult == true)
            {
                viewModel.LoadTracksCommand.Execute(null);
            }
        }
    }
}

