using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SonarDistributorApp.Models.DTOs;
using SonarDistributorApp.Services;
using System.Collections.ObjectModel;
using System.IO;

namespace SonarDistributorApp.ViewModels;

public partial class UploadViewModel : ObservableObject
{
    private readonly AlbumService _albumService;
    private MusicFinderService? _musicFinderService;
    private ImageDownloadService? _imageDownloadService;
    private MusicDownloadService? _musicDownloadService;
    private FfmpegService? _ffmpegService;

    [ObservableProperty]
    private string albumName = string.Empty;

    [ObservableProperty]
    private string? coverImagePath;

    [ObservableProperty]
    private ObservableCollection<string> authors = new();

    [ObservableProperty]
    private string newAuthor = string.Empty;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private double uploadProgress;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private string? successMessage;

    [ObservableProperty]
    private int? createdAlbumId;

    [ObservableProperty]
    private string playlistLink = string.Empty;

    [ObservableProperty]
    private PlaylistMetadataDTO? playlistMetadata;

    [ObservableProperty]
    private bool isPlaylistLoaded;

    [ObservableProperty]
    private DateTime? setPublicOnDate;

    public event Action<int, List<FoundTrackDTO>>? PlaylistAlbumCreated;

    public UploadViewModel(AlbumService albumService)
    {
        _albumService = albumService;
    }

    public void SetServices(
        MusicFinderService musicFinderService,
        MusicDownloadService musicDownloadService,
        ImageDownloadService imageDownloadService,
        FfmpegService ffmpegService)
    {
        _musicFinderService = musicFinderService;
        _musicDownloadService = musicDownloadService;
        _imageDownloadService = imageDownloadService;
        _ffmpegService = ffmpegService;
    }

    [RelayCommand]
    private void AddAuthor()
    {
        if (!string.IsNullOrWhiteSpace(NewAuthor) && !Authors.Contains(NewAuthor))
        {
            Authors.Add(NewAuthor);
            NewAuthor = string.Empty;
        }
    }

    [RelayCommand]
    private void RemoveAuthor(string author)
    {
        Authors.Remove(author);
    }

    [RelayCommand]
    private async Task UploadAlbumAsync()
    {
        if (string.IsNullOrWhiteSpace(AlbumName))
        {
            ErrorMessage = "Введите название альбома";
            return;
        }

        if (string.IsNullOrWhiteSpace(CoverImagePath))
        {
            ErrorMessage = "Выберите обложку альбома";
            return;
        }

        if (!Authors.Any())
        {
            ErrorMessage = "Добавьте хотя бы одного автора";
            return;
        }

        IsLoading = true;
        ErrorMessage = null;
        SuccessMessage = null;
        UploadProgress = 0;

        try
        {
            using var coverStream = File.OpenRead(CoverImagePath);
            var coverFileName = Path.GetFileName(CoverImagePath);

            UploadProgress = 50;
            var response = await _albumService.CreateAlbumAsync(AlbumName, coverStream, coverFileName, Authors);
            UploadProgress = 100;

            if (response.Success && response.Data != null)
            {
                CreatedAlbumId = response.Data.Id;
                
                // Если указана дата публикации, устанавливаем видимость
                if (SetPublicOnDate.HasValue)
                {
                    await SetAlbumVisibilityAfterCreationAsync(response.Data.Id);
                }
                
                SuccessMessage = $"Альбом '{response.Data.Name}' успешно создан! Теперь вы можете добавить треки по ссылке.";
            }
            else
            {
                ErrorMessage = response.Message ?? "Ошибка создания альбома";
                if (response.Errors != null && response.Errors.Any())
                {
                    ErrorMessage += ": " + string.Join(", ", response.Errors);
                }
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка загрузки: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
            UploadProgress = 0;
        }
    }

    [RelayCommand]
    private async Task LoadPlaylistAsync()
    {
        if (string.IsNullOrWhiteSpace(PlaylistLink))
        {
            ErrorMessage = "Введите ссылку на плейлист";
            return;
        }

        if (_musicFinderService == null)
        {
            ErrorMessage = "Сервис поиска музыки не инициализирован";
            return;
        }

        IsLoading = true;
        ErrorMessage = null;
        SuccessMessage = null;
        IsPlaylistLoaded = false;
        PlaylistMetadata = null;

        try
        {
            var metadata = await _musicFinderService.GetPlaylistMetadataAsync(PlaylistLink);
            
            if (metadata == null)
            {
                ErrorMessage = "Не удалось получить метаданные плейлиста";
                return;
            }

            if (!metadata.Tracks.Any())
            {
                ErrorMessage = "Плейлист пуст или треки не найдены";
                return;
            }

            PlaylistMetadata = metadata;
            
            // Fill album name
            AlbumName = metadata.Name;
            
            // Fill authors
            Authors.Clear();
            foreach (var author in metadata.Authors)
            {
                if (!Authors.Contains(author))
                {
                    Authors.Add(author);
                }
            }

            // Download cover image if available
            if (!string.IsNullOrWhiteSpace(metadata.CoverImageUrl) && _imageDownloadService != null)
            {
                var coverPath = await _imageDownloadService.DownloadImageAsync(metadata.CoverImageUrl);
                if (!string.IsNullOrWhiteSpace(coverPath) && File.Exists(coverPath))
                {
                    CoverImagePath = coverPath;
                }
            }

            IsPlaylistLoaded = true;
            SuccessMessage = $"Плейлист загружен: {metadata.Tracks.Count} треков, {metadata.Authors.Count} авторов";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка загрузки плейлиста: {ex.Message}";
            LogService.LogError("Ошибка загрузки плейлиста", ex);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task CreateAlbumFromPlaylistAsync()
    {
        if (PlaylistMetadata == null || !PlaylistMetadata.Tracks.Any())
        {
            ErrorMessage = "Сначала загрузите плейлист";
            return;
        }

        if (string.IsNullOrWhiteSpace(AlbumName))
        {
            ErrorMessage = "Введите название альбома";
            return;
        }

        if (string.IsNullOrWhiteSpace(CoverImagePath))
        {
            ErrorMessage = "Выберите обложку альбома";
            return;
        }

        if (!Authors.Any())
        {
            ErrorMessage = "Добавьте хотя бы одного автора";
            return;
        }

        IsLoading = true;
        ErrorMessage = null;
        SuccessMessage = null;
        UploadProgress = 0;

        try
        {
            using var coverStream = File.OpenRead(CoverImagePath);
            var coverFileName = Path.GetFileName(CoverImagePath);

            UploadProgress = 30;
            var response = await _albumService.CreateAlbumAsync(AlbumName, coverStream, coverFileName, Authors);
            UploadProgress = 50;

            if (response.Success && response.Data != null)
            {
                CreatedAlbumId = response.Data.Id;
                UploadProgress = 60;
                
                // Если указана дата публикации, устанавливаем видимость
                if (SetPublicOnDate.HasValue)
                {
                    await SetAlbumVisibilityAfterCreationAsync(response.Data.Id);
                }
                
                // Trigger event to open link download dialog with all tracks pre-selected
                PlaylistAlbumCreated?.Invoke(response.Data.Id, PlaylistMetadata.Tracks);
                
                UploadProgress = 100;
                SuccessMessage = $"Альбом '{response.Data.Name}' создан! Начинается загрузка треков...";
            }
            else
            {
                ErrorMessage = response.Message ?? "Ошибка создания альбома";
                if (response.Errors != null && response.Errors.Any())
                {
                    ErrorMessage += ": " + string.Join(", ", response.Errors);
                }
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка создания альбома: {ex.Message}";
            LogService.LogError("Ошибка создания альбома из плейлиста", ex);
        }
        finally
        {
            IsLoading = false;
            UploadProgress = 0;
        }
    }

    private async Task SetAlbumVisibilityAfterCreationAsync(int albumId)
    {
        try
        {
            // Загружаем список статусов видимости
            var statusesResponse = await _albumService.GetVisibilityStatusesAsync();
            if (statusesResponse.Success && statusesResponse.Data != null && statusesResponse.Data.Any())
            {
                // Ищем статус "Visible" или используем первый доступный
                var visibleStatus = statusesResponse.Data.FirstOrDefault(s => 
                    s.Name.Equals("Visible", StringComparison.OrdinalIgnoreCase)) 
                    ?? statusesResponse.Data.FirstOrDefault();

                if (visibleStatus != null && visibleStatus.Id > 0)
                {
                    var updateDto = new UpdateVisibilityStateDTO
                    {
                        VisibilityStatusId = visibleStatus.Id,
                        SetPublicOn = SetPublicOnDate
                    };

                    var updateResponse = await _albumService.UpdateAlbumVisibilityAsync(albumId, updateDto);
                    if (!updateResponse.Success)
                    {
                        LogService.LogError($"Ошибка установки видимости альбома: {updateResponse.Message}", null);
                    }
                }
                else
                {
                    LogService.LogError("Не удалось найти подходящий статус видимости для установки", null);
                }
            }
            else
            {
                LogService.LogError("Не удалось загрузить список статусов видимости", null);
            }
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка установки видимости альбома: {ex.Message}", ex);
            // Не показываем ошибку пользователю, так как альбом уже создан
        }
    }
}

