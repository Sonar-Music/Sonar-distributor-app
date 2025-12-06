using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SonarDistributorApp.Models.DTOs;
using SonarDistributorApp.Services;
using System.Collections.ObjectModel;

namespace SonarDistributorApp.ViewModels;

public partial class TrackEditViewModel : ObservableObject
{
    private readonly TrackService _trackService;
    private readonly AlbumService _albumService;
    private readonly TrackDTO _originalTrack;

    [ObservableProperty]
    private string title;

    [ObservableProperty]
    private bool isExplicit;

    [ObservableProperty]
    private bool drivingDisturbingNoises;

    [ObservableProperty]
    private ObservableCollection<AuthorDTO> userArtists = new();

    [ObservableProperty]
    private string searchArtistName = string.Empty;

    [ObservableProperty]
    private bool isSearching;

    [ObservableProperty]
    private string? searchErrorMessage;

    [ObservableProperty]
    private ArtistDTO? foundArtist;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private string? successMessage;

    [ObservableProperty]
    private int durationInSeconds;

    // Visibility properties
    [ObservableProperty]
    private VisibilityStateDTO? visibilityState;

    [ObservableProperty]
    private ObservableCollection<VisibilityStatusDTO> availableVisibilityStatuses = new();

    [ObservableProperty]
    private int? selectedVisibilityStatusId;

    [ObservableProperty]
    private DateTime? setPublicOnDate;

    public TrackDTO Track => _originalTrack;

    public event Action<TrackDTO>? TrackUpdated;
    public event Action? RequestClose;

    public TrackEditViewModel(TrackService trackService, AlbumService albumService, TrackDTO track)
    {
        _trackService = trackService;
        _albumService = albumService;
        _originalTrack = track;
        Title = track.Title;
        IsExplicit = track.IsExplicit;
        DrivingDisturbingNoises = track.DrivingDisturbingNoises;
        DurationInSeconds = track.DurationInSeconds;
        
        // Загружаем всех авторов
        foreach (var artist in track.Artists)
        {
            UserArtists.Add(artist);
        }

        // Загружаем статусы видимости, затем текущее состояние
        _ = LoadVisibilityAndStatusAsync();
    }

    [RelayCommand]
    private async Task SearchArtistAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchArtistName))
        {
            SearchErrorMessage = "Введите имя артиста";
            FoundArtist = null;
            return;
        }

        IsSearching = true;
        SearchErrorMessage = null;
        FoundArtist = null;

        try
        {
            var response = await _trackService.SearchArtistsAsync(SearchArtistName.Trim());
            if (response.Success && response.Data != null && response.Data.Any())
            {
                // Берем первого найденного артиста
                FoundArtist = response.Data.First();
                SearchErrorMessage = null;
            }
            else
            {
                SearchErrorMessage = response.Message ?? "Артист не найден";
                FoundArtist = null;
            }
        }
        catch (Exception ex)
        {
            SearchErrorMessage = $"Ошибка поиска: {ex.Message}";
            FoundArtist = null;
        }
        finally
        {
            IsSearching = false;
        }
    }

    [RelayCommand]
    private async Task AddFoundArtistAsAuthorAsync()
    {
        if (FoundArtist == null)
            return;

        // Проверяем, не добавлен ли уже этот артист (по ArtistId или по имени)
        if (UserArtists.Any(a => 
            (a.ArtistId.HasValue && a.ArtistId.Value == FoundArtist.Id) ||
            a.Pseudonym.Equals(FoundArtist.Name, StringComparison.OrdinalIgnoreCase)))
        {
            SearchErrorMessage = "Этот артист уже добавлен как автор";
            return;
        }

        IsLoading = true;
        ErrorMessage = null;
        SearchErrorMessage = null;

        try
        {
            // Создаем AuthorDTO для артиста с ArtistId
            var authorDto = new AuthorDTO
            {
                Pseudonym = FoundArtist.Name,
                ArtistId = FoundArtist.Id
            };

            var response = await _trackService.AddArtistToTrackAsync(_originalTrack.Id, authorDto);
            if (response.Success)
            {
                // Обновляем список авторов
                UserArtists.Add(authorDto);
                FoundArtist = null;
                SearchArtistName = string.Empty;
                SuccessMessage = $"Автор '{authorDto.Pseudonym}' успешно добавлен";
                
                // Обновляем трек
                var trackResponse = await _trackService.GetTrackByIdAsync(_originalTrack.Id);
                if (trackResponse.Success && trackResponse.Data != null)
                {
                    // Обновляем список авторов из ответа
                    UserArtists.Clear();
                    foreach (var artist in trackResponse.Data.Artists)
                    {
                        UserArtists.Add(artist);
                    }
                    TrackUpdated?.Invoke(trackResponse.Data);
                }
            }
            else
            {
                ErrorMessage = response.Message ?? "Ошибка добавления автора";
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
    private async Task RemoveArtistAsync(AuthorDTO artist)
    {
        if (artist == null)
            return;

        // TODO: Добавить endpoint для удаления автора из трека
        // Пока просто удаляем из списка
        UserArtists.Remove(artist);
    }

    [RelayCommand]
    private async Task SaveTrackAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        SuccessMessage = null;

        try
        {
            var updateDto = new UpdateTrackDTO
            {
                Title = Title,
                IsExplicit = IsExplicit,
                DrivingDisturbingNoises = DrivingDisturbingNoises
            };

            var response = await _trackService.UpdateTrackInfoAsync(_originalTrack.Id, updateDto);
            if (response.Success && response.Data != null)
            {
                SuccessMessage = "Трек успешно обновлен";
                TrackUpdated?.Invoke(response.Data);
                RequestClose?.Invoke();
            }
            else
            {
                ErrorMessage = response.Message ?? "Ошибка обновления трека";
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

    private async Task LoadVisibilityAndStatusAsync()
    {
        await LoadVisibilityStatusesAsync();
        await LoadTrackVisibilityAsync();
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
            }
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка загрузки статусов видимости: {ex.Message}", ex);
        }
    }

    [RelayCommand]
    private async Task LoadTrackVisibilityAsync()
    {
        try
        {
            var response = await _trackService.GetTrackVisibilityAsync(_originalTrack.Id);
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
            LogService.LogError($"Ошибка загрузки видимости трека: {ex.Message}", ex);
        }
    }

    [RelayCommand]
    private async Task UpdateTrackVisibilityAsync()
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

            var response = await _trackService.UpdateTrackVisibilityStateAsync(_originalTrack.Id, updateDto);
            if (response.Success)
            {
                SuccessMessage = "Видимость трека успешно обновлена";
                // Перезагружаем состояние видимости
                await LoadTrackVisibilityAsync();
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

