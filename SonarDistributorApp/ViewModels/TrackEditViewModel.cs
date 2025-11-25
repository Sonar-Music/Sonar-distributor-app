using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SonarDistributorApp.Models.DTOs;
using SonarDistributorApp.Services;
using System.Collections.ObjectModel;

namespace SonarDistributorApp.ViewModels;

public partial class TrackEditViewModel : ObservableObject
{
    private readonly TrackService _trackService;
    private readonly UserService _userService;
    private readonly TrackDTO _originalTrack;

    [ObservableProperty]
    private string title;

    [ObservableProperty]
    private bool isExplicit;

    [ObservableProperty]
    private bool drivingDisturbingNoises;

    // Только авторы-пользователи (ArtistId != null)
    [ObservableProperty]
    private ObservableCollection<AuthorDTO> userArtists = new();

    [ObservableProperty]
    private string searchNickname = string.Empty;

    [ObservableProperty]
    private bool isSearching;

    [ObservableProperty]
    private string? searchErrorMessage;

    [ObservableProperty]
    private NonSensetiveUserDTO? foundUser;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private string? successMessage;

    [ObservableProperty]
    private int durationInSeconds;

    public TrackDTO Track => _originalTrack;

    public event Action<TrackDTO>? TrackUpdated;
    public event Action? RequestClose;

    public TrackEditViewModel(TrackService trackService, UserService userService, TrackDTO track)
    {
        _trackService = trackService;
        _userService = userService;
        _originalTrack = track;
        Title = track.Title;
        IsExplicit = track.IsExplicit;
        DrivingDisturbingNoises = track.DrivingDisturbingNoises;
        DurationInSeconds = track.DurationInSeconds;
        
        // Загружаем всех авторов (показываем всех, фильтрация по типу будет на сервере)
        // В будущем можно добавить фильтрацию только пользователей
        foreach (var artist in track.Artists)
        {
            UserArtists.Add(artist);
        }
    }

    [RelayCommand]
    private async Task SearchUserAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchNickname))
        {
            SearchErrorMessage = "Введите ник пользователя";
            FoundUser = null;
            return;
        }

        IsSearching = true;
        SearchErrorMessage = null;
        FoundUser = null;

        try
        {
            var response = await _userService.SearchUserByNicknameAsync(SearchNickname.Trim());
            if (response.Success && response.Data != null)
            {
                FoundUser = response.Data;
                SearchErrorMessage = null;
            }
            else
            {
                SearchErrorMessage = response.Message ?? "Пользователь не найден";
                FoundUser = null;
            }
        }
        catch (Exception ex)
        {
            SearchErrorMessage = $"Ошибка поиска: {ex.Message}";
            FoundUser = null;
        }
        finally
        {
            IsSearching = false;
        }
    }

    [RelayCommand]
    private async Task AddFoundUserAsArtistAsync()
    {
        if (FoundUser == null)
            return;

        // Проверяем, не добавлен ли уже этот пользователь (по PublicIdentifier)
        if (UserArtists.Any(a => a.Pseudonym.Equals(FoundUser.PublicIdentifier, StringComparison.OrdinalIgnoreCase)))
        {
            SearchErrorMessage = "Этот пользователь уже добавлен как автор";
            return;
        }

        IsLoading = true;
        ErrorMessage = null;
        SearchErrorMessage = null;

        try
        {
            // Создаем AuthorDTO для пользователя
            // Используем PublicIdentifier как Pseudonym
            // ArtistId оставляем null - сервер создаст TrackArtist только с Pseudonym
            var authorDto = new AuthorDTO
            {
                Pseudonym = FoundUser.PublicIdentifier,
                ArtistId = null // Пользователи добавляются без ArtistId, только с Pseudonym
            };

            var response = await _trackService.AddArtistToTrackAsync(_originalTrack.Id, authorDto);
            if (response.Success)
            {
                // Обновляем список авторов
                UserArtists.Add(authorDto);
                FoundUser = null;
                SearchNickname = string.Empty;
                SuccessMessage = $"Автор '{authorDto.Pseudonym}' успешно добавлен";
                
                // Обновляем трек
                var trackResponse = await _trackService.GetTrackByIdAsync(_originalTrack.Id);
                if (trackResponse.Success && trackResponse.Data != null)
                {
                    // Обновляем список авторов из ответа (только пользователи)
                    UserArtists.Clear();
                    foreach (var artist in trackResponse.Data.Artists)
                    {
                        // Показываем только авторов-пользователей (ArtistId != null)
                        // Но так как мы добавляем без ArtistId, показываем всех
                        // TODO: Уточнить логику отображения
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
}

