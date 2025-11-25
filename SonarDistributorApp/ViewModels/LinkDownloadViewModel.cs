using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SonarDistributorApp.Models.DTOs;
using SonarDistributorApp.Services;
using System.Collections.ObjectModel;
using System.IO;
using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace SonarDistributorApp.ViewModels;

public partial class LinkDownloadViewModel : ObservableObject
{
    private readonly MusicFinderService _musicFinderService;
    private readonly MusicDownloadService _musicDownloadService;
    private readonly AlbumService _albumService;
    private readonly FfmpegService _ffmpegService;
    private readonly int? _albumId;
    private readonly UploadViewModel? _uploadViewModel;

    [ObservableProperty]
    private string link = string.Empty;

    [ObservableProperty]
    private ObservableCollection<FoundTrackDTO> foundTracks = new();

    private ObservableCollection<FoundTrackDTO> _selectedTracks = new();
    
    public ObservableCollection<FoundTrackDTO> SelectedTracks
    {
        get => _selectedTracks;
        set
        {
            if (_selectedTracks != null)
            {
                _selectedTracks.CollectionChanged -= SelectedTracks_CollectionChanged;
            }
            
            SetProperty(ref _selectedTracks, value);
            
            if (_selectedTracks != null)
            {
                _selectedTracks.CollectionChanged += SelectedTracks_CollectionChanged;
            }
            
            UpdateSelectAllState();
        }
    }
    
    private void SelectedTracks_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        UpdateSelectAllState();
    }

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private double progress;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private string? successMessage;

    [ObservableProperty]
    private string currentStatus = string.Empty;

    [ObservableProperty]
    private bool isAllSelected;

    public event EventHandler? DownloadCompleted;

    public LinkDownloadViewModel(
        MusicFinderService musicFinderService,
        MusicDownloadService musicDownloadService,
        AlbumService albumService,
        FfmpegService ffmpegService,
        int? albumId = null,
        UploadViewModel? uploadViewModel = null,
        List<FoundTrackDTO>? preloadedTracks = null)
    {
        _musicFinderService = musicFinderService;
        _musicDownloadService = musicDownloadService;
        _albumService = albumService;
        _ffmpegService = ffmpegService;
        _albumId = albumId;
        _uploadViewModel = uploadViewModel;
        
        // Subscribe to collection changes for "Select All" functionality
        _selectedTracks.CollectionChanged += SelectedTracks_CollectionChanged;

        // Preload tracks if provided (for playlist upload)
        if (preloadedTracks != null && preloadedTracks.Any())
        {
            foreach (var track in preloadedTracks)
            {
                FoundTracks.Add(track);
                SelectedTracks.Add(track); // Pre-select all tracks from playlist
            }
            IsAllSelected = true;
        }
    }

    [RelayCommand]
    private async Task FindTracksAsync()
    {
        if (string.IsNullOrWhiteSpace(Link))
        {
            ErrorMessage = "Введите ссылку на трек или плейлист";
            return;
        }

        IsLoading = true;
        ErrorMessage = null;
        SuccessMessage = null;
        FoundTracks.Clear();
        SelectedTracks.Clear();
        IsAllSelected = false;
        CurrentStatus = "Поиск треков...";

        try
        {
            var tracks = await _musicFinderService.FindAsync(Link);
            
            if (tracks == null || !tracks.Any())
            {
                ErrorMessage = "Треки не найдены. Проверьте ссылку.";
                CurrentStatus = string.Empty;
                return;
            }

                   foreach (var track in tracks)
                   {
                       FoundTracks.Add(track);
                   }

                   CurrentStatus = $"Найдено треков: {tracks.Count}";
                   IsAllSelected = false;
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Spotify"))
        {
            ErrorMessage = "Spotify не включен в настройках. Откройте appsettings.json и установите SpotifySettings:Enabled в true, затем укажите ClientId и ClientSecret.";
            CurrentStatus = string.Empty;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка при поиске: {ex.Message}\n\nДетали: {ex.GetType().Name}";
            CurrentStatus = string.Empty;
            // Логируем в консоль для отладки
            Console.WriteLine($"Ошибка поиска треков: {ex}");
            Console.WriteLine($"StackTrace: {ex.StackTrace}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void ToggleTrackSelection(FoundTrackDTO track)
    {
        if (track == null) return;

        if (SelectedTracks.Contains(track))
        {
            SelectedTracks.Remove(track);
        }
        else
        {
            SelectedTracks.Add(track);
        }
        
        // Update "Select All" checkbox state
        UpdateSelectAllState();
    }

    [RelayCommand]
    private void ToggleSelectAll()
    {
        if (IsAllSelected)
        {
            // Deselect all
            SelectedTracks.Clear();
        }
        else
        {
            // Select all
            SelectedTracks.Clear();
            foreach (var track in FoundTracks)
            {
                SelectedTracks.Add(track);
            }
        }
        
        IsAllSelected = !IsAllSelected;
    }

    private void UpdateSelectAllState()
    {
        if (FoundTracks.Count == 0)
        {
            IsAllSelected = false;
            return;
        }
        
        IsAllSelected = SelectedTracks.Count == FoundTracks.Count && 
                       FoundTracks.All(t => SelectedTracks.Contains(t));
    }

    [RelayCommand]
    private async Task DownloadSelectedAsync()
    {
        if (!SelectedTracks.Any())
        {
            ErrorMessage = "Выберите хотя бы один трек для загрузки";
            return;
        }

        if (_albumId == null)
        {
            ErrorMessage = "ID альбома не указан";
            return;
        }

        IsLoading = true;
        ErrorMessage = null;
        SuccessMessage = null;
        Progress = 0;
        CurrentStatus = "Начало загрузки...";

        var totalTracks = SelectedTracks.Count;
        var successCount = 0;
        var failCount = 0;
        var startTime = DateTime.UtcNow;

        try
        {
            LogService.LogRequest("DOWNLOAD_SELECTED_TRACKS", $"Начало загрузки {totalTracks} треков в альбом {_albumId.Value} (многопоточная загрузка)");
            
            // Ограничение количества одновременных загрузок (3-5 потоков)
            const int maxConcurrentDownloads = 4;
            var semaphore = new SemaphoreSlim(maxConcurrentDownloads, maxConcurrentDownloads);
            var completedCount = 0;
            var lockObject = new object();

            // Функция для обработки одного трека
            async Task ProcessTrackAsync(FoundTrackDTO track, int trackIndex)
            {
                await semaphore.WaitAsync();
                try
                {
                    lock (lockObject)
                    {
                        CurrentStatus = $"Загрузка {trackIndex + 1}/{totalTracks}: {track.Name}";
                    }
                    
                    LogService.LogRequest("DOWNLOAD_TRACK_TO_ALBUM", $"Трек {trackIndex + 1}/{totalTracks}: {track.Name} (Link: {track.Link})");

                    try
                    {
                        if (string.IsNullOrWhiteSpace(track.Link))
                        {
                            LogService.LogError($"Трек {track.Name}: пустая ссылка", null);
                            Interlocked.Increment(ref failCount);
                            return;
                        }

                        // Download track to temporary file
                        // Try to download as MP3 first using yt-dlp if available, otherwise use YoutubeExplode
                        var tempFileName = $"{Guid.NewGuid()}.mp3";
                        var tempFilePath = Path.Combine(Path.GetTempPath(), tempFileName);

                        LogService.LogRequest("DOWNLOAD_TRACK_TO_ALBUM", $"Скачивание трека {track.Name} в {tempFilePath}");
                        var downloadStartTime = DateTime.UtcNow;
                        
                        try
                        {
                            // Try yt-dlp first (can convert to MP3 directly)
                            await _musicDownloadService.DownloadAsync(track.Link, tempFilePath, SonarDistributorApp.Services.DownloadProvider.YoutubeDLSharp);
                        }
                        catch (InvalidOperationException)
                        {
                            // yt-dlp not available, fallback to YoutubeExplode
                            LogService.LogRequest("DOWNLOAD_TRACK_TO_ALBUM", "yt-dlp недоступен, используется YoutubeExplode");
                            await _musicDownloadService.DownloadAsync(track.Link, tempFilePath, SonarDistributorApp.Services.DownloadProvider.YoutubeExplode);
                        }
                        
                        var downloadDuration = DateTime.UtcNow - downloadStartTime;
                        LogService.LogResponse("DOWNLOAD_TRACK_TO_ALBUM", track.Name, 200, $"Скачивание завершено за {downloadDuration.TotalSeconds:F1}с", downloadDuration);

                        if (!File.Exists(tempFilePath))
                        {
                            LogService.LogError($"Трек {track.Name}: файл не найден после скачивания", null);
                            Interlocked.Increment(ref failCount);
                            return;
                        }

                        var fileInfo = new FileInfo(tempFilePath);
                        var originalSize = fileInfo.Length;
                        var finalFilePath = tempFilePath;
                        
                        // Check actual file format by reading file signature
                        var actualFormat = await DetectFileFormatAsync(tempFilePath);
                        var isMp3 = actualFormat == "mp3";
                        
                        if (!isMp3)
                        {
                            if (_ffmpegService.IsAvailable())
                            {
                                LogService.LogRequest("CONVERT_TO_MP3", $"Файл {track.Name} не является MP3, конвертация через FFmpeg...");
                                var convertedPath = await _ffmpegService.ConvertToMp3Async(tempFilePath);
                                
                                if (convertedPath != null && File.Exists(convertedPath))
                                {
                                    // Delete original file and use converted one
                                    try
                                    {
                                        File.Delete(tempFilePath);
                                    }
                                    catch { }
                                    
                                    finalFilePath = convertedPath;
                                    LogService.LogResponse("CONVERT_TO_MP3", track.Name, 200, "Конвертация в MP3 успешна", TimeSpan.Zero);
                                }
                                else
                                {
                                    LogService.LogError($"Трек {track.Name}: не удалось конвертировать в MP3", null);
                                    Interlocked.Increment(ref failCount);
                                    try { File.Delete(tempFilePath); } catch { }
                                    return;
                                }
                            }
                            else
                            {
                                LogService.LogError($"Трек {track.Name}: файл не является MP3, а FFmpeg недоступен", null);
                                Interlocked.Increment(ref failCount);
                                try { File.Delete(tempFilePath); } catch { }
                                return;
                            }
                        }
                        
                        var finalFileInfo = new FileInfo(finalFilePath);
                        var finalSize = finalFileInfo.Length;
                        
                        // Sanitize filename - remove invalid characters and ensure .mp3 extension
                        var sanitizedFileName = SanitizeFileName(track.Name);
                        var fileName = $"{sanitizedFileName}.mp3";
                        
                        LogService.LogRequest("UPLOAD_TRACK_TO_ALBUM", $"Загрузка трека {track.Name} в альбом {_albumId.Value} (размер: {finalSize / 1024.0 / 1024.0:F2} MB, имя файла: {fileName}, путь: {finalFilePath})");
                        var uploadStartTime = DateTime.UtcNow;
                        
                    // Upload to album
                    // Pass the actual file path (finalFilePath) so GetContentTypeFromFileName can read the file signature
                    // The fileName is used only for the form field name
                    using var fileStream = File.OpenRead(finalFilePath);
                    
                    // Extract artists from track metadata
                    // All track artists are extracted and sent as AdditionalArtists (AuthorDTO)
                    // Server will automatically add album artists and merge with additional artists
                    var trackArtists = new List<AuthorDTO>();
                    if (!string.IsNullOrWhiteSpace(track.AuthorName))
                    {
                        // Parse authors (may be comma-separated)
                        var artistNames = track.AuthorName
                            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Where(a => !string.IsNullOrWhiteSpace(a))
                            .ToList();
                        
                        // Create AuthorDTO objects from artist names
                        // ArtistId is not available from metadata, so it will be null
                        // Server creates TrackArtist with Pseudonym as-is (does not search for artist in database)
                        foreach (var artistName in artistNames)
                        {
                            trackArtists.Add(new AuthorDTO
                            {
                                Pseudonym = artistName,
                                ArtistId = null // Pseudonym will be stored as-is, no database lookup
                            });
                        }
                        
                        if (trackArtists.Any())
                        {
                            LogService.LogRequest("TRACK_ARTISTS", $"Трек '{track.Name}': авторы трека ({trackArtists.Count}): {string.Join(", ", trackArtists.Select(a => a.Pseudonym))}");
                        }
                    }
                    
                    var response = await _albumService.AddTrackToAlbumAsync(
                        _albumId.Value,
                        track.Name,
                        isExplicit: false,
                        drivingDisturbingNoises: false,
                        lowQualityFile: fileStream,
                        lowQualityFileName: finalFilePath, // Pass actual path for format detection
                        mediumQualityFile: null,
                        mediumQualityFileName: null,
                        highQualityFile: null,
                        highQualityFileName: null,
                        additionalArtists: trackArtists.Any() ? trackArtists : null
                    );

                        var uploadDuration = DateTime.UtcNow - uploadStartTime;
                        
                        // Clean up temp file(s)
                        try
                        {
                            if (File.Exists(tempFilePath) && tempFilePath != finalFilePath)
                            {
                                File.Delete(tempFilePath);
                            }
                            if (File.Exists(finalFilePath))
                            {
                                File.Delete(finalFilePath);
                            }
                        }
                        catch (Exception deleteEx)
                        {
                            LogService.LogError($"Ошибка при удалении временного файла", deleteEx);
                        }

                        if (response.Success)
                        {
                            LogService.LogResponse("UPLOAD_TRACK_TO_ALBUM", track.Name, 200, $"Трек успешно загружен в альбом за {uploadDuration.TotalSeconds:F1}с", uploadDuration);
                            Interlocked.Increment(ref successCount);
                            
                            // Authors are not automatically added to album authors
                            // Album authors should be set only from playlist/album metadata (e.g., Spotify)
                        }
                        else
                        {
                            LogService.LogError($"Трек {track.Name}: ошибка загрузки на сервер - {response.Message}", null);
                            Interlocked.Increment(ref failCount);
                        }
                    }
                    catch (Exception ex)
                    {
                        Interlocked.Increment(ref failCount);
                        LogService.LogError($"Ошибка при обработке трека {track.Name}: {ex.Message}", ex);
                    }
                    finally
                    {
                        var completed = Interlocked.Increment(ref completedCount);
                        lock (lockObject)
                        {
                            Progress = (double)completed / totalTracks * 100;
                        }
                    }
                }
                finally
                {
                    semaphore.Release();
                }
            }

            // Запускаем все задачи параллельно
            var tasks = SelectedTracks.Select((track, index) => ProcessTrackAsync(track, index)).ToArray();
            await Task.WhenAll(tasks);
            
            var totalDuration = DateTime.UtcNow - startTime;
            LogService.LogResponse("DOWNLOAD_SELECTED_TRACKS", $"Альбом {_albumId.Value}", 200, $"Завершено: успешно {successCount}, ошибок {failCount}", totalDuration);

            if (successCount > 0)
            {
                SuccessMessage = $"Успешно загружено треков: {successCount}";
                if (failCount > 0)
                {
                    SuccessMessage += $". Ошибок: {failCount}";
                }
                
                // Close dialog after a short delay to show success message
                await Task.Delay(1000);
                DownloadCompleted?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                ErrorMessage = "Не удалось загрузить ни одного трека";
            }

            CurrentStatus = string.Empty;
            SelectedTracks.Clear();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка при загрузке: {ex.Message}";
            CurrentStatus = string.Empty;
        }
        finally
        {
            IsLoading = false;
            Progress = 0;
        }
    }

    private string SanitizeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return "track";

        // Remove invalid file name characters
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = new string(fileName
            .Where(c => !invalidChars.Contains(c))
            .ToArray());

        // Remove leading/trailing dots and spaces
        sanitized = sanitized.Trim('.', ' ');

        // Replace multiple spaces with single space
        sanitized = Regex.Replace(sanitized, @"\s+", " ");

        // Limit length to 200 characters
        if (sanitized.Length > 200)
        {
            sanitized = sanitized.Substring(0, 200);
        }

        // If empty after sanitization, use default name
        if (string.IsNullOrWhiteSpace(sanitized))
        {
            sanitized = "track";
        }

        return sanitized;
    }

    private async Task<bool> VerifyMp3FileAsync(string filePath)
    {
        try
        {
            using var fileStream = File.OpenRead(filePath);
            var buffer = new byte[11]; // Read more bytes for better detection
            var bytesRead = await fileStream.ReadAsync(buffer, 0, 11);
            
            if (bytesRead < 3)
            {
                LogService.LogError($"Файл {filePath}: слишком маленький для проверки ({bytesRead} байт)", null);
                return false;
            }

            // Log first bytes for debugging
            var hexString = string.Join(" ", buffer.Take(bytesRead).Select(b => b.ToString("X2")));
            LogService.LogRequest("VERIFY_MP3", $"Проверка файла {Path.GetFileName(filePath)}, первые байты: {hexString}");

            // MP3 files can start with:
            // 1. ID3 tag: "ID3" (49 44 33) - ID3v2 tag
            // 2. MPEG frame sync: FF followed by various values (E0-FF range for second byte)
            // 3. Some files might have other headers
            
            // Check for ID3v2 tag (most common)
            if (bytesRead >= 3 && buffer[0] == 0x49 && buffer[1] == 0x44 && buffer[2] == 0x33)
            {
                LogService.LogResponse("VERIFY_MP3", Path.GetFileName(filePath), 200, "Обнаружен ID3v2 тег", TimeSpan.Zero);
                return true;
            }

            // Check for ID3v1 tag at the end (we'd need to check end of file, but let's focus on start)
            
            // Check for MPEG frame sync (FF followed by E0-FF for second byte)
            // Valid MPEG audio sync patterns:
            // - FF E0-FF (MPEG-1 Layer 3)
            // - FF F0-FF (MPEG-2 Layer 3)
            // - FF FA-FB (MPEG-1 Layer 3, common)
            // - FF F2-F3 (MPEG-2 Layer 3, common)
            if (buffer[0] == 0xFF)
            {
                // Second byte should be in range E0-FF for MPEG audio
                // But we also accept F0-FF for MPEG-2
                if (buffer[1] >= 0xE0 && buffer[1] <= 0xFF)
                {
                    // Third byte should have specific patterns for MPEG audio
                    // Bit pattern: AAAAABBC (A = bitrate, B = sample rate, C = padding)
                    // We'll be more lenient - just check that it's not all zeros
                    if (bytesRead >= 3 && buffer[2] != 0x00)
                    {
                        LogService.LogResponse("VERIFY_MP3", Path.GetFileName(filePath), 200, "Обнаружен MPEG frame sync", TimeSpan.Zero);
                        return true;
                    }
                }
            }

            // If file has .mp3 extension and reasonable size, accept it
            // (Some MP3 files might have unusual headers)
            var fileInfo = new FileInfo(filePath);
            if (fileInfo.Extension.Equals(".mp3", StringComparison.OrdinalIgnoreCase) && fileInfo.Length > 1000)
            {
                LogService.LogResponse("VERIFY_MP3", Path.GetFileName(filePath), 200, "Принят по расширению и размеру (нестандартный заголовок)", TimeSpan.Zero);
                return true;
            }

            LogService.LogError($"Файл {Path.GetFileName(filePath)}: не распознан как MP3 (первые байты: {hexString})", null);
            return false;
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка при проверке MP3 файла {filePath}: {ex.Message}", ex);
            return false;
        }
    }

    private async Task<string?> DetectFileFormatAsync(string filePath)
    {
        try
        {
            using var fileStream = File.OpenRead(filePath);
            var buffer = new byte[12];
            var bytesRead = await fileStream.ReadAsync(buffer, 0, 12);
            
            if (bytesRead < 4)
                return null;

            // Check for WebM/Matroska signature: 1A 45 DF A3
            if (buffer[0] == 0x1A && buffer[1] == 0x45 && buffer[2] == 0xDF && buffer[3] == 0xA3)
            {
                return "webm";
            }

            // Check for MP3 ID3v2 tag: ID3 (49 44 33)
            if (buffer[0] == 0x49 && buffer[1] == 0x44 && buffer[2] == 0x33)
            {
                return "mp3";
            }

            // Check for MP3 frame sync: FF followed by E0-FF
            if (buffer[0] == 0xFF && buffer[1] >= 0xE0 && buffer[1] <= 0xFF)
            {
                return "mp3";
            }

            // Check for M4A/MP4: ftyp box starts at offset 4
            if (bytesRead >= 8 && buffer[4] == 0x66 && buffer[5] == 0x74 && buffer[6] == 0x79 && buffer[7] == 0x70)
            {
                return "m4a";
            }

            return null;
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка при определении формата файла {filePath}: {ex.Message}", ex);
            return null;
        }
    }

}

