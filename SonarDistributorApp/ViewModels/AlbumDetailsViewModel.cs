using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SonarDistributorApp.Models.DTOs;
using SonarDistributorApp.Services;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace SonarDistributorApp.ViewModels;

public partial class AlbumDetailsViewModel : ObservableObject
{
    private readonly AlbumService _albumService;
    private readonly TrackService _trackService;

    [ObservableProperty]
    private AlbumResponseDTO album;

    [ObservableProperty]
    private ObservableCollection<TrackDTO> tracks = new();

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private string? successMessage;

    [ObservableProperty]
    private string newAlbumName;

    // Visibility properties
    [ObservableProperty]
    private VisibilityStateDTO? visibilityState;

    [ObservableProperty]
    private ObservableCollection<VisibilityStatusDTO> availableVisibilityStatuses = new();

    [ObservableProperty]
    private int? selectedVisibilityStatusId;

    [ObservableProperty]
    private DateTime? setPublicOnDate;

    partial void OnSelectedVisibilityStatusIdChanged(int? value)
    {
        OnPropertyChanged(nameof(SelectedStatusName));
    }

    partial void OnSetPublicOnDateChanged(DateTime? value)
    {
        OnPropertyChanged(nameof(SetPublicOnDateText));
    }

    public string SelectedStatusName
    {
        get
        {
            if (!SelectedVisibilityStatusId.HasValue)
                return "Не выбран";
            
            var status = AvailableVisibilityStatuses.FirstOrDefault(s => s.Id == SelectedVisibilityStatusId.Value);
            return status?.Name ?? "Не выбран";
        }
    }

    public string SetPublicOnDateText
    {
        get
        {
            if (!SetPublicOnDate.HasValue)
                return "Не установлено";
            return SetPublicOnDate.Value.ToString("dd.MM.yyyy");
        }
    }

    public event Action<TrackDTO>? TrackUpdated;

    public AlbumDetailsViewModel(AlbumService albumService, TrackService trackService, AlbumResponseDTO album)
    {
        _albumService = albumService;
        _trackService = trackService;
        Album = album;
        NewAlbumName = album.Name;
        
        // Load tracks immediately when view model is created
        LoadTracksCommand.ExecuteAsync(null);
        
        // Загружаем статусы видимости, затем текущее состояние
        _ = LoadVisibilityAndStatusAsync();
    }

    [RelayCommand]
    private async Task LoadTracksAsync()
    {
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var response = await _albumService.GetAlbumTracksAsync(Album.Id);
            if (response.Success && response.Data != null && response.Data.Any())
            {
                Tracks.Clear();
                foreach (var track in response.Data)
                {
                    Tracks.Add(track);
                }
            }
            else
            {
                // If endpoint doesn't exist or returns empty, clear tracks but don't show error
                // The UI will show Album.TrackCount as fallback
                Tracks.Clear();
                
                // Only show error if it's not a 404 (endpoint might not exist)
                if (response.Message != null && 
                    !response.Message.Contains("404") && 
                    !response.Message.Contains("Not Found") &&
                    !response.Message.Contains("empty list"))
                {
                    var errorDetails = response.Message;
                    if (response.Errors != null && response.Errors.Any())
                    {
                        errorDetails += $"\nДетали: {string.Join(", ", response.Errors)}";
                    }
                    ErrorMessage = errorDetails;
                }
            }
        }
        catch (Exception ex)
        {
            // Don't show error for network issues - just log silently
            // The UI will show Album.TrackCount as fallback
            Tracks.Clear();
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task UpdateAlbumNameAsync()
    {
        if (string.IsNullOrWhiteSpace(NewAlbumName) || NewAlbumName == Album.Name)
            return;

        IsLoading = true;
        ErrorMessage = null;
        SuccessMessage = null;

        try
        {
            var response = await _albumService.UpdateAlbumNameAsync(Album.Id, NewAlbumName);
            if (response.Success && response.Data != null)
            {
                Album = response.Data;
                SuccessMessage = "Название альбома обновлено";
            }
            else
            {
                ErrorMessage = response.Message ?? "Ошибка обновления названия";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task UpdateCoverAsync(string coverPath)
    {
        if (string.IsNullOrWhiteSpace(coverPath))
            return;

        IsLoading = true;
        ErrorMessage = null;
        SuccessMessage = null;

        try
        {
            using var coverStream = File.OpenRead(coverPath);
            var coverFileName = Path.GetFileName(coverPath);
            var response = await _albumService.UpdateAlbumCoverAsync(Album.Id, coverStream, coverFileName);
            
            if (response.Success)
            {
                SuccessMessage = "Обложка обновлена";
            }
            else
            {
                ErrorMessage = response.Message ?? "Ошибка обновления обложки";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task DeleteTrackAsync(TrackDTO track)
    {
        if (track == null) return;

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var response = await _trackService.DeleteTrackAsync(track.Id);
            if (response.Success)
            {
                Tracks.Remove(track);
            }
            else
            {
                ErrorMessage = response.Message ?? "Ошибка удаления трека";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка удаления: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void EditTrack(TrackDTO track)
    {
        if (track == null) return;
        TrackUpdated?.Invoke(track);
    }

    private async Task LoadVisibilityAndStatusAsync()
    {
        await LoadVisibilityStatusesAsync();
        await LoadAlbumVisibilityAsync();
    }

    [RelayCommand]
    private async Task LoadVisibilityStatusesAsync()
    {
        try
        {
            var response = await _albumService.GetVisibilityStatusesAsync();
            if (response.Success && response.Data != null)
            {
                       AvailableVisibilityStatuses.Clear();
                       foreach (var status in response.Data)
                       {
                           AvailableVisibilityStatuses.Add(status);
                       }
                       
                       // Уведомляем об изменении computed properties
                       OnPropertyChanged(nameof(SelectedStatusName));
                   }
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка загрузки статусов видимости: {ex.Message}", ex);
        }
    }

    [RelayCommand]
    private async Task LoadAlbumVisibilityAsync()
    {
        try
        {
            var response = await _albumService.GetAlbumVisibilityAsync(Album.Id);
            if (response.Success && response.Data != null)
            {
                VisibilityState = response.Data;
                
                // Устанавливаем SelectedVisibilityStatusId только если статусы уже загружены
                // и выбранный статус существует в списке
                if (AvailableVisibilityStatuses.Any(s => s.Id == response.Data.StatusId))
                {
                    SelectedVisibilityStatusId = response.Data.StatusId;
                }
                else if (AvailableVisibilityStatuses.Any())
                {
                    // Если текущий статус не найден, используем первый доступный
                    SelectedVisibilityStatusId = AvailableVisibilityStatuses.First().Id;
                }
                
                SetPublicOnDate = response.Data.SetPublicOn;
            }
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка загрузки видимости альбома: {ex.Message}", ex);
        }
    }

    [RelayCommand]
    private async Task UpdateAlbumVisibilityAsync()
    {
        // Проверяем, что статусы загружены
        if (!AvailableVisibilityStatuses.Any())
        {
            ErrorMessage = "Статусы видимости еще не загружены. Пожалуйста, подождите...";
            return;
        }

        if (!SelectedVisibilityStatusId.HasValue || SelectedVisibilityStatusId.Value <= 0)
        {
            ErrorMessage = "Выберите статус видимости";
            return;
        }

        // Проверяем, что выбранный статус существует в списке доступных
        if (!AvailableVisibilityStatuses.Any(s => s.Id == SelectedVisibilityStatusId.Value))
        {
            ErrorMessage = "Выбранный статус видимости недействителен";
            return;
        }

        IsLoading = true;
        ErrorMessage = null;
        SuccessMessage = null;

        try
        {
            var updateDto = new UpdateVisibilityStateDTO
            {
                VisibilityStatusId = SelectedVisibilityStatusId.Value,
                SetPublicOn = SetPublicOnDate
            };

            var response = await _albumService.UpdateAlbumVisibilityAsync(Album.Id, updateDto);
            if (response.Success)
            {
                SuccessMessage = "Видимость альбома успешно обновлена";
                // Перезагружаем состояние видимости
                await LoadAlbumVisibilityAsync();
            }
            else
            {
                ErrorMessage = response.Message ?? "Ошибка обновления видимости";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }
}

