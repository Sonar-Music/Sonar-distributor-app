using System.Net.Http;
using System.IO;

namespace SonarDistributorApp.Services;

public class ImageDownloadService
{
    private readonly HttpClient _httpClient;

    public ImageDownloadService()
    {
        _httpClient = new HttpClient();
    }

    public async Task<string?> DownloadImageAsync(string imageUrl, string? outputPath = null)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            LogService.LogError("DownloadImageAsync: пустой URL изображения", null);
            return null;
        }

        var startTime = DateTime.UtcNow;
        LogService.LogRequest("DOWNLOAD_IMAGE", imageUrl);

        try
        {
            var response = await _httpClient.GetAsync(imageUrl);
            if (!response.IsSuccessStatusCode)
            {
                LogService.LogError($"DownloadImageAsync: ошибка загрузки изображения. Status: {response.StatusCode}", null);
                return null;
            }

            var imageBytes = await response.Content.ReadAsByteArrayAsync();
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "image/jpeg";
            
            // Determine file extension from content type
            var extension = contentType switch
            {
                "image/jpeg" or "image/jpg" => "jpg",
                "image/png" => "png",
                "image/gif" => "gif",
                "image/webp" => "webp",
                _ => "jpg"
            };

            var finalOutputPath = outputPath ?? Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.{extension}");
            
            await File.WriteAllBytesAsync(finalOutputPath, imageBytes);

            var duration = DateTime.UtcNow - startTime;
            var fileSize = imageBytes.Length;
            LogService.LogResponse("DOWNLOAD_IMAGE", imageUrl, 200, $"Изображение скачано: {finalOutputPath} (размер: {fileSize / 1024.0:F2} KB)", duration);

            return finalOutputPath;
        }
        catch (Exception ex)
        {
            var duration = DateTime.UtcNow - startTime;
            LogService.LogError($"DownloadImageAsync: ошибка при скачивании изображения '{imageUrl}': {ex.Message}", ex);
            return null;
        }
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}

