using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SonarDistributorApp.Models.DTOs;
using SonarDistributorApp.Services;
using System.Collections.ObjectModel;

namespace SonarDistributorApp.ViewModels;

public partial class AlbumsViewModel : ObservableObject
{
    private readonly AlbumService _albumService;

    [ObservableProperty]
    private ObservableCollection<AlbumResponseDTO> albums = new();

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private AlbumResponseDTO? selectedAlbum;

    public event Action<AlbumResponseDTO>? AlbumSelected;
    public event Action<string>? DistributorNameLoaded;

    public AlbumsViewModel(AlbumService albumService)
    {
        _albumService = albumService;
    }

    [RelayCommand]
    private void OpenAlbum(AlbumResponseDTO album)
    {
        if (album != null)
        {
            AlbumSelected?.Invoke(album);
        }
    }

    [RelayCommand]
    private async Task LoadAlbumsAsync()
    {
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var response = await _albumService.GetAllAlbumsAsync();
            if (response.Success && response.Data != null)
            {
                Albums.Clear();
                foreach (var album in response.Data)
                {
                    Albums.Add(album);
                }
                
                // Extract distributor name from first album if available
                if (Albums.Count > 0 && !string.IsNullOrEmpty(Albums[0].DistributorName))
                {
                    DistributorNameLoaded?.Invoke(Albums[0].DistributorName);
                }
            }
            else
            {
                var errorDetails = response.Message ?? "Не удалось загрузить альбомы";
                if (response.Errors != null && response.Errors.Any())
                {
                    errorDetails += $"\nДетали: {string.Join(", ", response.Errors)}";
                }
                ErrorMessage = errorDetails;
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка загрузки альбомов: {ex.Message}\n{ex.StackTrace}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task DeleteAlbumAsync(AlbumResponseDTO album)
    {
        if (album == null) return;

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var response = await _albumService.DeleteAlbumAsync(album.Id);
            if (response.Success)
            {
                Albums.Remove(album);
            }
            else
            {
                ErrorMessage = response.Message ?? "Ошибка удаления альбома";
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

    public ObservableCollection<AlbumResponseDTO> FilteredAlbums
    {
        get
        {
            if (string.IsNullOrWhiteSpace(SearchText))
                return Albums;

            var filtered = Albums.Where(a => 
                a.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                a.DistributorName.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

            return new ObservableCollection<AlbumResponseDTO>(filtered);
        }
    }
}

