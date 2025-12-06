using System.IO;
using System.Windows.Media.Imaging;
using SonarDistributorApp.Models;

namespace SonarDistributorApp.Services;

public class BlobService
{
    private readonly ApiClient _apiClient;
    private readonly Dictionary<int, string> _cachedImagePaths = new();
    private readonly string _cacheDirectory;

    public BlobService(ApiClient apiClient)
    {
        _apiClient = apiClient;
        _cacheDirectory = Path.Combine(Path.GetTempPath(), "SonarDistributorApp", "ImageCache");
        
        // Ensure cache directory exists
        if (!Directory.Exists(_cacheDirectory))
        {
            Directory.CreateDirectory(_cacheDirectory);
        }
    }

    public async Task<string?> GetImagePathAsync(int fileId)
    {
        if (fileId <= 0)
        {
            return null;
        }

        // Check cache first
        if (_cachedImagePaths.TryGetValue(fileId, out var cachedPath) && File.Exists(cachedPath))
        {
            return cachedPath;
        }

        // Load from API
        try
        {
            var imageBytes = await _apiClient.GetBlobAsync(fileId);
            if (imageBytes == null || imageBytes.Length == 0)
            {
                return null;
            }

            // Determine file extension from content (try to detect image type)
            var extension = "jpg"; // default
            if (imageBytes.Length >= 4)
            {
                // Check for PNG signature
                if (imageBytes[0] == 0x89 && imageBytes[1] == 0x50 && imageBytes[2] == 0x4E && imageBytes[3] == 0x47)
                {
                    extension = "png";
                }
                // Check for JPEG signature
                else if (imageBytes[0] == 0xFF && imageBytes[1] == 0xD8)
                {
                    extension = "jpg";
                }
                // Check for GIF signature
                else if (imageBytes[0] == 0x47 && imageBytes[1] == 0x49 && imageBytes[2] == 0x46)
                {
                    extension = "gif";
                }
                // Check for WebP signature
                else if (imageBytes.Length >= 12 && 
                         imageBytes[0] == 0x52 && imageBytes[1] == 0x49 && 
                         imageBytes[2] == 0x46 && imageBytes[3] == 0x46 &&
                         imageBytes[8] == 0x57 && imageBytes[9] == 0x45 && 
                         imageBytes[10] == 0x42 && imageBytes[11] == 0x50)
                {
                    extension = "webp";
                }
            }

            var cachePath = Path.Combine(_cacheDirectory, $"{fileId}.{extension}");
            await File.WriteAllBytesAsync(cachePath, imageBytes);
            
            _cachedImagePaths[fileId] = cachePath;
            return cachePath;
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка загрузки blob {fileId}: {ex.Message}", ex);
            return null;
        }
    }

    public BitmapImage? GetImageSource(int fileId)
    {
        if (fileId <= 0)
        {
            return null;
        }

        // Try to get from cache synchronously (if already loaded)
        if (_cachedImagePaths.TryGetValue(fileId, out var cachedPath) && File.Exists(cachedPath))
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(cachedPath, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch (Exception ex)
            {
                LogService.LogError($"Ошибка создания BitmapImage из {cachedPath}: {ex.Message}", ex);
                return null;
            }
        }

        return null;
    }

    public void ClearCache()
    {
        _cachedImagePaths.Clear();
        try
        {
            if (Directory.Exists(_cacheDirectory))
            {
                foreach (var file in Directory.GetFiles(_cacheDirectory))
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch { }
                }
            }
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка очистки кэша изображений: {ex.Message}", ex);
        }
    }
}

