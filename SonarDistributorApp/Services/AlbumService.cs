using System.IO;
using System.Net.Http;
using System.Linq;
using SonarDistributorApp.Models;
using SonarDistributorApp.Models.DTOs;

namespace SonarDistributorApp.Services;

public class AlbumService
{
    private readonly ApiClient _apiClient;

    public AlbumService(ApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<ApiResponse<AlbumResponseDTO>> CreateAlbumAsync(string name, Stream coverStream, string coverFileName, IEnumerable<string> authors)
    {
        using var content = new MultipartFormDataContent();
        
        content.Add(new StringContent(name), "name");
        
        var coverContent = new StreamContent(coverStream);
        coverContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        content.Add(coverContent, "cover", coverFileName);
        
        foreach (var author in authors)
        {
            content.Add(new StringContent(author), "authors");
        }

        return await _apiClient.PostMultipartAsync<AlbumResponseDTO>("/api/Album", content);
    }

    public async Task<ApiResponse<AlbumResponseDTO>> UpdateAlbumNameAsync(int albumId, string newName)
    {
        return await _apiClient.PutAsync<AlbumResponseDTO>($"/api/Album/{albumId}/name?name={Uri.EscapeDataString(newName)}");
    }

    public async Task<ApiResponse<object>> UpdateAlbumCoverAsync(int albumId, Stream coverStream, string coverFileName)
    {
        using var content = new MultipartFormDataContent();
        
        var coverContent = new StreamContent(coverStream);
        coverContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        content.Add(coverContent, "file", coverFileName);

        return await _apiClient.PutMultipartAsync<object>($"/api/Album/{albumId}/cover", content);
    }

    public async Task<ApiResponse<object>> DeleteAlbumAsync(int albumId)
    {
        return await _apiClient.DeleteAsync<object>($"/api/Album/{albumId}");
    }

    public async Task<ApiResponse<TrackDTO>> AddTrackToAlbumAsync(int albumId, string title, bool isExplicit, bool drivingDisturbingNoises, 
        Stream? lowQualityFile, string? lowQualityFileName,
        Stream? mediumQualityFile, string? mediumQualityFileName,
        Stream? highQualityFile, string? highQualityFileName,
        IEnumerable<AuthorDTO>? additionalArtists = null)
    {
        using var content = new MultipartFormDataContent();
        
        // Используем названия полей как в Postman коллекции (с заглавной буквы)
        content.Add(new StringContent(title), "Title");
        content.Add(new StringContent(isExplicit.ToString().ToLower()), "IsExplicit");
        content.Add(new StringContent(drivingDisturbingNoises.ToString().ToLower()), "DrivingDisturbingNoises");
        
        // Добавляем дополнительных авторов, если они указаны
        // Все авторы трека передаются как AdditionalArtists в формате AuthorDTO
        // Сервер автоматически добавит авторов альбома и объединит с дополнительными
        if (additionalArtists != null)
        {
            var artistList = additionalArtists.Where(a => !string.IsNullOrWhiteSpace(a.Pseudonym)).ToList();
            if (artistList.Any())
            {
                LogService.LogRequest("UPLOAD_TRACK_ARTISTS", $"Дополнительные авторы трека '{title}' ({artistList.Count}): {string.Join(", ", artistList.Select(a => a.Pseudonym))}");
                
                // ASP.NET Core model binding expects indexed format: AdditionalArtists[0].Pseudonym, AdditionalArtists[0].ArtistId, etc.
                for (int i = 0; i < artistList.Count; i++)
                {
                    var artist = artistList[i];
                    content.Add(new StringContent(artist.Pseudonym), $"AdditionalArtists[{i}].Pseudonym");
                    if (artist.ArtistId.HasValue)
                    {
                        content.Add(new StringContent(artist.ArtistId.Value.ToString()), $"AdditionalArtists[{i}].ArtistId");
                    }
                }
            }
        }

        if (lowQualityFile != null && !string.IsNullOrEmpty(lowQualityFileName))
        {
            var lowContent = new StreamContent(lowQualityFile);
            
            // Determine actual content type based on file signature (not just extension)
            // YouTube usually downloads WebM or M4A, not MP3
            var contentType = GetContentTypeFromFileName(lowQualityFileName);
            lowContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
            
            // Extract just the filename for the form field (not the full path)
            var formFileName = Path.GetFileName(lowQualityFileName);
            LogService.LogRequest("UPLOAD_TRACK_TO_ALBUM", $"Content-Type для {formFileName}: {contentType} (путь: {lowQualityFileName})");
            
            // Используем название поля как в Postman (с заглавной буквы)
            // Use just the filename in the form, not the full path
            content.Add(lowContent, "LowQualityAudioFile", formFileName);
        }

        if (mediumQualityFile != null && !string.IsNullOrEmpty(mediumQualityFileName))
        {
            var mediumContent = new StreamContent(mediumQualityFile);
            var contentType = GetContentTypeFromFileName(mediumQualityFileName);
            mediumContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
            // Используем название поля как в Postman (с заглавной буквы)
            content.Add(mediumContent, "MediumQualityAudioFile", mediumQualityFileName);
        }

        if (highQualityFile != null && !string.IsNullOrEmpty(highQualityFileName))
        {
            var highContent = new StreamContent(highQualityFile);
            var contentType = GetContentTypeFromFileName(highQualityFileName);
            highContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
            // Используем название поля как в Postman (с заглавной буквы)
            content.Add(highContent, "HighQualityAudioFile", highQualityFileName);
        }

        return await _apiClient.PostMultipartAsync<TrackDTO>($"/api/Album/{albumId}/add", content);
    }

    public async Task<ApiResponse<List<AlbumResponseDTO>>> GetAllAlbumsAsync()
    {
        // GET /api/Album - returns all albums for current distributor
        // According to documentation: OkResponse<IEnumerable<AlbumResponseDTO>>
        var response = await _apiClient.GetAsync<IEnumerable<AlbumResponseDTO>>("/api/Album");
        
        if (response.Success && response.Data != null)
        {
            return new ApiResponse<List<AlbumResponseDTO>>
            {
                Success = response.Success,
                Message = response.Message,
                Data = response.Data.ToList(),
                Errors = response.Errors,
                Details = response.Details
            };
        }
        
        // Return error response converted to List type
        return new ApiResponse<List<AlbumResponseDTO>>
        {
            Success = response.Success,
            Message = response.Message,
            Data = null,
            Errors = response.Errors,
            Details = response.Details
        };
    }

    public async Task<ApiResponse<List<TrackDTO>>> GetAlbumTracksAsync(int albumId)
    {
        // Try GET /api/Album/{albumId}/tracks (similar to playlist tracks endpoint)
        var response = await _apiClient.GetAsync<IEnumerable<TrackDTO>>($"/api/Album/{albumId}/tracks");
        
        if (response.Success && response.Data != null)
        {
            return new ApiResponse<List<TrackDTO>>
            {
                Success = response.Success,
                Message = response.Message,
                Data = response.Data.ToList(),
                Errors = response.Errors,
                Details = response.Details
            };
        }
        
        return new ApiResponse<List<TrackDTO>>
        {
            Success = response.Success,
            Message = response.Message,
            Data = null,
            Errors = response.Errors,
            Details = response.Details
        };
    }

    private string GetContentTypeFromFileName(string fileName)
    {
        // First, try to detect actual file format by reading file header
        string? actualFormat = null;
        try
        {
            if (File.Exists(fileName))
            {
                using var fileStream = File.OpenRead(fileName);
                var buffer = new byte[12];
                var bytesRead = fileStream.Read(buffer, 0, 12);
                
                if (bytesRead >= 4)
                {
                    // Check for WebM/Matroska signature: 1A 45 DF A3
                    if (buffer[0] == 0x1A && buffer[1] == 0x45 && buffer[2] == 0xDF && buffer[3] == 0xA3)
                    {
                        actualFormat = "webm";
                        LogService.LogRequest("DETECT_FILE_FORMAT", $"Файл {Path.GetFileName(fileName)}: обнаружен WebM по сигнатуре");
                    }
                    // Check for MP3 ID3v2 tag: ID3 (49 44 33)
                    else if (buffer[0] == 0x49 && buffer[1] == 0x44 && buffer[2] == 0x33)
                    {
                        actualFormat = "mp3";
                        LogService.LogRequest("DETECT_FILE_FORMAT", $"Файл {Path.GetFileName(fileName)}: обнаружен MP3 (ID3v2) по сигнатуре");
                    }
                    // Check for MP3 frame sync: FF followed by E0-FF
                    else if (buffer[0] == 0xFF && buffer[1] >= 0xE0 && buffer[1] <= 0xFF)
                    {
                        actualFormat = "mp3";
                        LogService.LogRequest("DETECT_FILE_FORMAT", $"Файл {Path.GetFileName(fileName)}: обнаружен MP3 (frame sync) по сигнатуре");
                    }
                    // Check for M4A/MP4: ftyp box starts at offset 4, but we can check for common patterns
                    // M4A files often start with 00 00 00 XX ftyp
                    else if (bytesRead >= 8 && buffer[4] == 0x66 && buffer[5] == 0x74 && buffer[6] == 0x79 && buffer[7] == 0x70)
                    {
                        actualFormat = "m4a";
                        LogService.LogRequest("DETECT_FILE_FORMAT", $"Файл {Path.GetFileName(fileName)}: обнаружен M4A/MP4 по сигнатуре");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка при определении формата файла {fileName}: {ex.Message}", ex);
        }

        // If format detected, use it
        if (!string.IsNullOrEmpty(actualFormat))
        {
            return actualFormat switch
            {
                "webm" => "audio/webm",
                "m4a" => "audio/mp4",
                "mp4" => "audio/mp4",
                "mp3" => "audio/mpeg",
                "ogg" => "audio/ogg",
                _ => "audio/mpeg"
            };
        }

        // Check if there's a .format metadata file
        var formatPath = fileName + ".format";
        if (File.Exists(formatPath))
        {
            try
            {
                var metadataFormat = File.ReadAllText(formatPath).Trim().ToLowerInvariant();
                LogService.LogRequest("DETECT_FILE_FORMAT", $"Файл {Path.GetFileName(fileName)}: формат из метаданных: {metadataFormat}");
                return metadataFormat switch
                {
                    "webm" => "audio/webm",
                    "m4a" => "audio/mp4",
                    "mp4" => "audio/mp4",
                    "mp3" => "audio/mpeg",
                    "ogg" => "audio/ogg",
                    _ => "audio/mpeg"
                };
            }
            catch { }
        }

        // Fallback: try to determine from file extension
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        LogService.LogRequest("DETECT_FILE_FORMAT", $"Файл {Path.GetFileName(fileName)}: формат по расширению: {extension}");
        return extension switch
        {
            ".mp3" => "audio/mpeg",
            ".webm" => "audio/webm",
            ".m4a" => "audio/mp4",
            ".mp4" => "audio/mp4",
            ".ogg" => "audio/ogg",
            ".wav" => "audio/wav",
            ".flac" => "audio/flac",
            _ => "audio/mpeg" // Default fallback
        };
    }

    /// <summary>
    /// Получить список всех статусов видимости
    /// </summary>
    public async Task<ApiResponse<IEnumerable<VisibilityStatusDTO>>> GetVisibilityStatusesAsync()
    {
        return await _apiClient.GetAsync<IEnumerable<VisibilityStatusDTO>>("/api/AuthDistributor/visibility-statuses");
    }

    /// <summary>
    /// Получить состояние видимости альбома
    /// </summary>
    public async Task<ApiResponse<VisibilityStateDTO>> GetAlbumVisibilityAsync(int albumId)
    {
        return await _apiClient.GetAsync<VisibilityStateDTO>($"/api/AuthDistributor/album/{albumId}/visibility");
    }

    /// <summary>
    /// Обновить состояние видимости альбома
    /// </summary>
    public async Task<ApiResponse<object>> UpdateAlbumVisibilityAsync(int albumId, UpdateVisibilityStateDTO dto)
    {
        return await _apiClient.PutAsync<object>($"/api/AuthDistributor/album/{albumId}/visibility", dto);
    }
}

