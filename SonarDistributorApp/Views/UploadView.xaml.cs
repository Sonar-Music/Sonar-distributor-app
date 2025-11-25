using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SonarDistributorApp.Services;
using SonarDistributorApp.ViewModels;

namespace SonarDistributorApp.Views;

public partial class UploadView : UserControl
{
    private MusicFinderService? _musicFinderService;
    private MusicDownloadService? _musicDownloadService;
    private AlbumService? _albumService;
    private FfmpegService? _ffmpegService;
    private ImageDownloadService? _imageDownloadService;

    public UploadView()
    {
        InitializeComponent();
    }

    public void SetServices(
        MusicFinderService musicFinderService, 
        MusicDownloadService musicDownloadService, 
        AlbumService albumService, 
        FfmpegService ffmpegService,
        ImageDownloadService imageDownloadService)
    {
        _musicFinderService = musicFinderService;
        _musicDownloadService = musicDownloadService;
        _albumService = albumService;
        _ffmpegService = ffmpegService;
        _imageDownloadService = imageDownloadService;

        // Set services in ViewModel
        if (DataContext is UploadViewModel viewModel)
        {
            viewModel.SetServices(musicFinderService, musicDownloadService, imageDownloadService, ffmpegService);
            viewModel.PlaylistAlbumCreated += ViewModel_PlaylistAlbumCreated;
        }
    }

    private void SelectCoverButton_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Filter = "Image files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png|All files (*.*)|*.*",
            Title = "Выберите обложку альбома"
        };

        if (openFileDialog.ShowDialog() == true)
        {
            if (DataContext is UploadViewModel viewModel)
            {
                viewModel.CoverImagePath = openFileDialog.FileName;
            }
        }
    }

    private void AddTracksByLinkButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is UploadViewModel viewModel && viewModel.CreatedAlbumId.HasValue)
        {
            OpenLinkDownloadDialog(viewModel, viewModel.CreatedAlbumId.Value);
        }
    }

    private void ViewModel_PlaylistAlbumCreated(int albumId, System.Collections.Generic.List<SonarDistributorApp.Models.DTOs.FoundTrackDTO> tracks)
    {
        if (DataContext is UploadViewModel viewModel)
        {
            OpenLinkDownloadDialog(viewModel, albumId, tracks);
        }
    }

    private void OpenLinkDownloadDialog(UploadViewModel viewModel, int albumId, System.Collections.Generic.List<SonarDistributorApp.Models.DTOs.FoundTrackDTO>? preloadedTracks = null)
    {
        if (_musicFinderService == null || _musicDownloadService == null || _albumService == null || _ffmpegService == null)
        {
            MessageBox.Show("Сервисы не инициализированы", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var linkViewModel = new LinkDownloadViewModel(
            _musicFinderService, 
            _musicDownloadService, 
            _albumService, 
            _ffmpegService, 
            albumId,
            viewModel,
            preloadedTracks);
        
        var dialog = new LinkDownloadDialog(linkViewModel)
        {
            Owner = Window.GetWindow(this)
        };

        dialog.ShowDialog();
        
        // После закрытия диалога загрузки треков, закрываем окно загрузки альбома
        // и возвращаемся к списку альбомов
        NavigateBackToAlbums();
    }
    
    private void NavigateBackToAlbums()
    {
        // Найти MainWindow и навигировать обратно к списку альбомов
        var mainWindow = Window.GetWindow(this) as SonarDistributorApp.MainWindow;
        mainWindow?.NavigateToViewByTag("Albums");
    }
}

