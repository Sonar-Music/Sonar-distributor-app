using System.IO;

namespace SonarDistributorApp.Services;

public class FileService
{
    public static bool IsValidImageFile(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return extension is ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp";
    }

    public static bool IsValidAudioFile(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return extension is ".mp3" or ".wav" or ".flac" or ".m4a" or ".aac" or ".ogg";
    }

    public static long GetFileSize(string filePath)
    {
        if (File.Exists(filePath))
        {
            return new FileInfo(filePath).Length;
        }
        return 0;
    }

    public static Stream OpenFileStream(string filePath)
    {
        return File.OpenRead(filePath);
    }

    public static string GetFileName(string filePath)
    {
        return Path.GetFileName(filePath);
    }
}

