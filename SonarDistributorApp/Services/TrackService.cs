using System.IO;
using System.Net.Http;
using SonarDistributorApp.Models;
using SonarDistributorApp.Models.DTOs;

namespace SonarDistributorApp.Services;

public class TrackService
{
    private readonly ApiClient _apiClient;

    public TrackService(ApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<ApiResponse<TrackDTO>> GetTrackByIdAsync(int trackId)
    {
        return await _apiClient.GetAsync<TrackDTO>($"/api/Track/{trackId}");
    }

    public async Task<ApiResponse<TrackDTO>> UpdateTrackInfoAsync(int trackId, UpdateTrackDTO updateDto)
    {
        return await _apiClient.PutAsync<TrackDTO>($"/api/Track/{trackId}", updateDto);
    }

    public async Task<ApiResponse<object>> UpdateTrackFileAsync(int trackId, int playbackQualityId, Stream audioFile, string fileName)
    {
        using var content = new MultipartFormDataContent();
        
        content.Add(new StringContent(playbackQualityId.ToString()), "playbackQualityId");
        
        var fileContent = new StreamContent(audioFile);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/mpeg");
        content.Add(fileContent, "file", fileName);

        return await _apiClient.PutMultipartAsync<object>($"/api/Track/{trackId}/audio-file", content);
    }

    public async Task<ApiResponse<object>> DeleteTrackAsync(int trackId)
    {
        return await _apiClient.DeleteAsync<object>($"/api/Track/{trackId}");
    }

    public async Task<ApiResponse<object>> UpdateTrackVisibilityAsync(int trackId, int visibilityStatusId)
    {
        return await _apiClient.PutAsync<object>($"/api/Track/{trackId}/visibility?visibilityStatusId={visibilityStatusId}");
    }

    /// <summary>
    /// Поиск артистов по запросу
    /// </summary>
    public async Task<ApiResponse<IEnumerable<ArtistDTO>>> SearchArtistsAsync(string query)
    {
        return await _apiClient.GetAsync<IEnumerable<ArtistDTO>>($"/api/AuthDistributor/artists/search?query={Uri.EscapeDataString(query)}");
    }

    /// <summary>
    /// Получить состояние видимости трека
    /// </summary>
    public async Task<ApiResponse<VisibilityStateDTO>> GetTrackVisibilityAsync(int trackId)
    {
        return await _apiClient.GetAsync<VisibilityStateDTO>($"/api/AuthDistributor/track/{trackId}/visibility");
    }

    /// <summary>
    /// Обновить состояние видимости трека
    /// </summary>
    public async Task<ApiResponse<object>> UpdateTrackVisibilityStateAsync(int trackId, UpdateVisibilityStateDTO dto)
    {
        return await _apiClient.PutAsync<object>($"/api/AuthDistributor/track/{trackId}/visibility", dto);
    }

    public async Task<ApiResponse<CursorPageDTO<TrackDTO>>> GetPlaylistTracksAsync(int playlistId, string? after = null, int limit = 20)
    {
        var endpoint = $"/api/Playlist/{playlistId}/tracks?limit={limit}";
        if (!string.IsNullOrEmpty(after))
        {
            endpoint += $"&after={Uri.EscapeDataString(after)}";
        }
        return await _apiClient.GetAsync<CursorPageDTO<TrackDTO>>(endpoint);
    }

    /// <summary>
    /// Добавить автора к треку
    /// </summary>
    public async Task<ApiResponse<object>> AddArtistToTrackAsync(int trackId, AuthorDTO authorDto)
    {
        return await _apiClient.PostAsync<object>($"/api/Track/{trackId}/artist", authorDto);
    }
}

