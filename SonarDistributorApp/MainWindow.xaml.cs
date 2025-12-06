using SonarDistributorApp.Models;
using SonarDistributorApp.Services;
using SonarDistributorApp.ViewModels;
using SonarDistributorApp.Views;
using System.Windows;

namespace SonarDistributorApp;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly Config _config;
    private readonly ApiClient _apiClient;
    private readonly AuthService _authService;
    private readonly AlbumService _albumService;
    private readonly TrackService _trackService;
    private readonly SpotifyService _spotifyService;
    private readonly MusicFinderService _musicFinderService;
    private readonly MusicDownloadService _musicDownloadService;
    private readonly FfmpegService _ffmpegService;
    private readonly ImageDownloadService _imageDownloadService;
    private readonly UserService _userService;
    private readonly BlobService _blobService;

    public MainWindow()
    {
        InitializeComponent();

        // Initialize services using configuration from App
        _config = App.AppConfig;
        _apiClient = new ApiClient(_config);
        _authService = new AuthService(_apiClient);
        _albumService = new AlbumService(_apiClient);
        _trackService = new TrackService(_apiClient);
        _userService = new UserService(_apiClient);
        _spotifyService = new SpotifyService(App.Configuration);
        _musicFinderService = new MusicFinderService(_spotifyService);
        _musicDownloadService = new MusicDownloadService();
        _ffmpegService = new FfmpegService();
        _imageDownloadService = new ImageDownloadService();
        _blobService = new BlobService(_apiClient);

        // Register BlobService in App for global access
        App.BlobServiceInstance = _blobService;

        // Subscribe to 401 Unauthorized events
        _apiClient.Unauthorized += ApiClient_Unauthorized;

        // Initialize ViewModel
        _viewModel = new MainViewModel(_authService);
        _viewModel.LogoutRequested += () =>
        {
            Dispatcher.Invoke(() =>
            {
                ShowLogin();
            });
        };
        DataContext = _viewModel;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        // Show login if not authenticated
        if (!_authService.IsAuthenticated)
        {
            ShowLogin();
        }
        else
        {
            ShowMainContent();
        }
    }

    private void ShowLogin()
    {
        var loginView = new LoginView();
        var loginViewModel = new LoginViewModel(_authService, (email) =>
        {
            _viewModel.IsAuthenticated = true;
            _viewModel.UserEmail = email;
            // Navigate to albums view
            NavigateToViewByTag("Albums");
        });
        loginView.DataContext = loginViewModel;
        _viewModel.NavigateToView(loginView);
    }

    private void ShowMainContent()
    {
        // Navigate to albums view
        NavigateToViewByTag("Albums");
    }

    public void NavigateToViewByTag(string? tag)
    {
        if (string.IsNullOrEmpty(tag)) return;

        object? view = null;
        switch (tag)
        {
            case "Albums":
                var albumsView = new AlbumsView();
                var albumsViewModel = new AlbumsViewModel(_albumService);
                albumsViewModel.AlbumSelected += OpenAlbum;
                albumsViewModel.DistributorNameLoaded += (name) => _viewModel.DistributorName = name;
                albumsView.DataContext = albumsViewModel;
                albumsView.SetServices(_musicFinderService, _musicDownloadService, _albumService, _ffmpegService, _viewModel, _imageDownloadService);
                view = albumsView;
                break;
        }

        if (view != null)
        {
            _viewModel.NavigateToView(view);
        }
    }

    public void OpenAlbum(Models.DTOs.AlbumResponseDTO album)
    {
        var albumDetailsView = new AlbumDetailsView();
        albumDetailsView.DataContext = new AlbumDetailsViewModel(_albumService, _trackService, album);
        albumDetailsView.SetServices(_musicFinderService, _musicDownloadService, _albumService, _trackService, _ffmpegService, _userService);
        _viewModel.NavigateToView(albumDetailsView);
    }


    private void ApiClient_Unauthorized(object? sender, EventArgs e)
    {
        // Clear authentication state
        _authService.Logout();
        _apiClient.SetAccessToken(null);
        _viewModel.IsAuthenticated = false;

        // Navigate to login screen on UI thread
        Dispatcher.Invoke(() =>
        {
            ShowLogin();
        });
    }

    private void TitleTextBlock_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        // Navigate to Albums view (main page)
        NavigateToViewByTag("Albums");
    }

}
