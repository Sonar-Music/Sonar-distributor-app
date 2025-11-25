using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SonarDistributorApp.Models.DTOs;
using SonarDistributorApp.Services;
using SonarDistributorApp.ViewModels;

namespace SonarDistributorApp.Views;

public partial class AlbumsView : UserControl
{
    private MusicFinderService? _musicFinderService;
    private MusicDownloadService? _musicDownloadService;
    private AlbumService? _albumService;
    private FfmpegService? _ffmpegService;
    private ImageDownloadService? _imageDownloadService;
    private MainViewModel? _mainViewModel;

    public AlbumsView()
    {
        InitializeComponent();
        Loaded += AlbumsView_Loaded;
    }

    public void SetServices(
        MusicFinderService musicFinderService,
        MusicDownloadService musicDownloadService,
        AlbumService albumService,
        FfmpegService ffmpegService,
        MainViewModel mainViewModel,
        ImageDownloadService imageDownloadService)
    {
        _musicFinderService = musicFinderService;
        _musicDownloadService = musicDownloadService;
        _albumService = albumService;
        _ffmpegService = ffmpegService;
        _imageDownloadService = imageDownloadService;
        _mainViewModel = mainViewModel;
    }

    private void AlbumsView_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is AlbumsViewModel viewModel)
        {
            viewModel.LoadAlbumsCommand.ExecuteAsync(null);
            viewModel.AlbumSelected += ViewModel_AlbumSelected;
        }
    }

    private void AlbumBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border border && border.Tag is AlbumResponseDTO album && DataContext is AlbumsViewModel viewModel)
        {
            viewModel.OpenAlbumCommand.Execute(album);
        }
    }

    private void ViewModel_AlbumSelected(AlbumResponseDTO album)
    {
        // Find MainWindow and navigate to album details
        var mainWindow = Window.GetWindow(this) as SonarDistributorApp.MainWindow;
        mainWindow?.OpenAlbum(album);
    }

    private void AddAlbumButton_Click(object sender, RoutedEventArgs e)
    {
        if (_musicFinderService == null || _musicDownloadService == null || _albumService == null || _ffmpegService == null || _imageDownloadService == null || _mainViewModel == null)
        {
            MessageBox.Show("Сервисы не инициализированы", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var uploadView = new UploadView();
        uploadView.DataContext = new UploadViewModel(_albumService);
        uploadView.SetServices(_musicFinderService, _musicDownloadService, _albumService, _ffmpegService, _imageDownloadService);
        _mainViewModel.NavigateToView(uploadView);
    }
}

