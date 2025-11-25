using System.Diagnostics;
using System.IO;
using YoutubeDLSharp;
using YoutubeDLSharp.Options;
using YoutubeExplode;
using YoutubeExplode.Videos.Streams;
using System;

namespace SonarDistributorApp.Services;

public enum DownloadProvider
{
    YoutubeExplode,
    YoutubeDLSharp
}

public class MusicDownloadService
{
    private readonly YoutubeDL _ytdl = new();
    private readonly YoutubeClient _youtube = new();
    private const DownloadProvider DefaultProvider = DownloadProvider.YoutubeExplode;

    public async Task<string?> DownloadAsync(string videoLink, string outputFilePath, DownloadProvider provider = DefaultProvider)
    {
        if (string.IsNullOrWhiteSpace(videoLink))
        {
            LogService.LogError("DownloadAsync: пустая ссылка на видео");
            throw new ArgumentException("Video link cannot be null or empty", nameof(videoLink));
        }

        if (string.IsNullOrWhiteSpace(outputFilePath))
        {
            LogService.LogError("DownloadAsync: пустой путь к файлу");
            throw new ArgumentException("Output file path cannot be null or empty", nameof(outputFilePath));
        }

        var startTime = DateTime.UtcNow;
        LogService.LogRequest("DOWNLOAD_TRACK", $"Link: {videoLink}, Output: {outputFilePath}, Provider: {provider}");

        try
        {
            var directory = Path.GetDirectoryName(outputFilePath);
            if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var result = await TryDownloadWithProvider(videoLink, outputFilePath, provider);
            var duration = DateTime.UtcNow - startTime;
            LogService.LogResponse("DOWNLOAD_TRACK", videoLink, 200, $"Успешно скачан: {outputFilePath}", duration);
            return result;
        }
        catch (Exception ex)
        {
            // Try fallback provider if primary fails
            if (provider == DefaultProvider)
            {
                var fallbackProvider = provider == DownloadProvider.YoutubeExplode 
                    ? DownloadProvider.YoutubeDLSharp 
                    : DownloadProvider.YoutubeExplode;
                
                LogService.LogError($"Ошибка при скачивании с провайдером {provider}, пробую {fallbackProvider}", ex);
                
                try
                {
                    var result = await TryDownloadWithProvider(videoLink, outputFilePath, fallbackProvider);
                    var duration = DateTime.UtcNow - startTime;
                    LogService.LogResponse("DOWNLOAD_TRACK", videoLink, 200, $"Успешно скачан (fallback {fallbackProvider}): {outputFilePath}", duration);
                    return result;
                }
                catch (Exception fallbackEx)
                {
                    var duration = DateTime.UtcNow - startTime;
                    LogService.LogError($"Ошибка при скачивании с обоими провайдерами: {ex.Message}", fallbackEx);
                    throw new Exception($"Download failed with both providers. Last error: {ex.Message}", ex);
                }
            }
            
            var duration2 = DateTime.UtcNow - startTime;
            LogService.LogError($"Ошибка при скачивании: {ex.Message}", ex);
            throw;
        }
    }

    private async Task<string?> TryDownloadWithProvider(string videoLink, string outputFilePath, DownloadProvider provider)
    {
        if (provider == DownloadProvider.YoutubeExplode)
        {
            return await DownloadWithYoutubeExplode(videoLink, outputFilePath);
        }
        else if (provider == DownloadProvider.YoutubeDLSharp)
        {
            return await DownloadWithYoutubeDLSharp(videoLink, outputFilePath);
        }
        return null;
    }

    private async Task<string?> DownloadWithYoutubeExplode(string videoLink, string outputFilePath)
    {
        var startTime = DateTime.UtcNow;
        LogService.LogRequest("DOWNLOAD_YOUTUBE_EXPLODE", videoLink);
        
        try
        {
            var video = await _youtube.Videos.GetAsync(videoLink);
            LogService.LogResponse("DOWNLOAD_YOUTUBE_EXPLODE", videoLink, 200, $"Получена информация о видео: {video.Title}", DateTime.UtcNow - startTime);
            
            StreamManifest streamManifest;
            IReadOnlyList<IAudioStreamInfo> audioStreams;
            
            try
            {
                streamManifest = await _youtube.Videos.Streams.GetManifestAsync(video.Id);
                audioStreams = streamManifest.GetAudioOnlyStreams().ToList();
                
                if (!audioStreams.Any())
                {
                    throw new Exception("No audio stream available");
                }
            }
            catch (Exception ex)
            {
                LogService.LogError($"Ошибка при получении аудио потока для {videoLink}: {ex.Message}", ex);
                throw new Exception($"Failed to get audio stream: {ex.Message}", ex);
            }

            // Get the best quality audio stream
            var audioStreamInfo = audioStreams
                .OrderByDescending(s => s.Bitrate.BitsPerSecond)
                .First();

            // Get actual container format (usually "webm", "mp4", "m4a", etc.)
            var container = audioStreamInfo.Container.Name;
            var tempFilePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.{container}");
            
            LogService.LogRequest("DOWNLOAD_YOUTUBE_EXPLODE", $"Скачивание в {tempFilePath} (формат: {container}, битрейт: {audioStreamInfo.Bitrate.BitsPerSecond / 1000} kbps)");
            var downloadStartTime = DateTime.UtcNow;
            
            try
            {
                await _youtube.Videos.Streams.DownloadAsync(audioStreamInfo, tempFilePath);
                
                var downloadDuration = DateTime.UtcNow - downloadStartTime;
                var fileSize = new FileInfo(tempFilePath).Length;
                LogService.LogResponse("DOWNLOAD_YOUTUBE_EXPLODE", videoLink, 200, $"Скачивание завершено за {downloadDuration.TotalSeconds:F1}с (размер: {fileSize / 1024.0 / 1024.0:F2} MB, формат: {container})", downloadDuration);
                
                // Copy to final location with .mp3 extension (for compatibility)
                // Note: The actual file format is {container}, but we save it as .mp3
                // The server should check the actual file content, not just the extension
                File.Copy(tempFilePath, outputFilePath, overwrite: true);
                
                // Store the actual format in a metadata file for later use
                var metadataPath = outputFilePath + ".format";
                try
                {
                    File.WriteAllText(metadataPath, container);
                }
                catch { }
                
                var totalDuration = DateTime.UtcNow - startTime;
                LogService.LogResponse("DOWNLOAD_YOUTUBE_EXPLODE", videoLink, 200, $"Файл сохранен: {outputFilePath} (исходный формат: {container})", totalDuration);
                
                return outputFilePath;
            }
            finally
            {
                if (File.Exists(tempFilePath))
                {
                    try { File.Delete(tempFilePath); } catch { }
                }
            }
        }
        catch (Exception ex)
        {
            var duration = DateTime.UtcNow - startTime;
            LogService.LogError($"Ошибка при скачивании через YoutubeExplode '{videoLink}': {ex.Message}", ex);
            throw;
        }
    }

    private async Task<string?> DownloadWithYoutubeDLSharp(string videoLink, string outputFilePath)
    {
        var startTime = DateTime.UtcNow;
        LogService.LogRequest("DOWNLOAD_YOUTUBE_DL_SHARP", videoLink);
        
        // Note: yt-dlp.exe should be available in the system PATH or specified path
        // For now, we'll try to use it if available
        var ytDlpPath = FindYtDlpPath();
        if (string.IsNullOrEmpty(ytDlpPath))
        {
            LogService.LogError("yt-dlp.exe не найден в системе");
            throw new InvalidOperationException("yt-dlp.exe not found. Please ensure yt-dlp is installed and available in PATH.");
        }

        LogService.LogRequest("DOWNLOAD_YOUTUBE_DL_SHARP", $"Используется yt-dlp: {ytDlpPath}");
        _ytdl.YoutubeDLPath = ytDlpPath;

        var tempMp3Path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.mp3");

        var options = new OptionSet
        {
            Output = tempMp3Path,
            Format = "bestaudio[ext=mp3]/bestaudio",
            AudioFormat = AudioConversionFormat.Mp3,
            ExtractAudio = true,
            AudioQuality = 0 // Best quality
        };

        try
        {
            var downloadStartTime = DateTime.UtcNow;
            var result = await _ytdl.RunVideoDownload(videoLink, overrideOptions: options);

            if (result.Success)
            {
                var downloadDuration = DateTime.UtcNow - downloadStartTime;
                LogService.LogResponse("DOWNLOAD_YOUTUBE_DL_SHARP", videoLink, 200, $"Скачивание завершено за {downloadDuration.TotalSeconds:F1}с", downloadDuration);
                
                // Copy to final location
                if (File.Exists(tempMp3Path))
                {
                    File.Copy(tempMp3Path, outputFilePath, overwrite: true);
                    File.Delete(tempMp3Path);
                }
                
                var totalDuration = DateTime.UtcNow - startTime;
                LogService.LogResponse("DOWNLOAD_YOUTUBE_DL_SHARP", videoLink, 200, $"Файл сохранен: {outputFilePath}", totalDuration);
                
                return outputFilePath;
            }
            else
            {
                var errorMessage = result.ErrorOutput != null && result.ErrorOutput.Any()
                    ? result.ErrorOutput[0]
                    : "Unknown error";
                var duration = DateTime.UtcNow - startTime;
                LogService.LogError($"YoutubeDLSharp скачивание не удалось: {errorMessage}", null);
                throw new Exception($"YoutubeDLSharp download failed: {errorMessage}");
            }
        }
        catch (Exception ex)
        {
            var duration = DateTime.UtcNow - startTime;
            LogService.LogError($"Ошибка при скачивании через YoutubeDLSharp '{videoLink}': {ex.Message}", ex);
            throw;
        }
        finally
        {
            if (File.Exists(tempMp3Path))
            {
                try { File.Delete(tempMp3Path); } catch { }
            }
        }
    }

    private string? FindYtDlpPath()
    {
        // Try common locations
        var possiblePaths = new[]
        {
            "yt-dlp.exe",
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "yt-dlp.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "yt-dlp", "yt-dlp.exe")
        };

        foreach (var path in possiblePaths)
        {
            if (File.Exists(path))
            {
                return path;
            }
        }

        // Try to find in PATH
        var pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrEmpty(pathEnv))
        {
            var paths = pathEnv.Split(Path.PathSeparator);
            foreach (var path in paths)
            {
                var fullPath = Path.Combine(path, "yt-dlp.exe");
                if (File.Exists(fullPath))
                {
                    return fullPath;
                }
            }
        }

        return null;
    }
}

