using System.Diagnostics;
using System.IO;

namespace SonarDistributorApp.Services;

public class FfmpegService
{
    private string GetFfmpegPath()
    {
        // Try to find ffmpeg.exe in appdata folder (relative to executable)
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var appdataPath = Path.Combine(baseDir, "ffmpeg.exe");
        if (File.Exists(appdataPath))
        {
            LogService.LogRequest("FFMPEG_PATH", $"Найден FFmpeg: {appdataPath}");
            return appdataPath;
        }

        // Try parent directory (for development - bin/Debug/net10.0-windows)
        var parentDir = Directory.GetParent(baseDir)?.FullName;
        if (!string.IsNullOrEmpty(parentDir))
        {
            var parentAppdataPath = Path.Combine(parentDir, "appdata", "ffmpeg.exe");
            if (File.Exists(parentAppdataPath))
            {
                LogService.LogRequest("FFMPEG_PATH", $"Найден FFmpeg (parent): {parentAppdataPath}");
                return parentAppdataPath;
            }
        }

        // Try root appdata folder (project root)
        var rootDir = Directory.GetParent(Directory.GetParent(baseDir)?.FullName ?? "")?.FullName;
        if (!string.IsNullOrEmpty(rootDir))
        {
            var rootAppdataPath = Path.Combine(rootDir, "appdata", "ffmpeg.exe");
            if (File.Exists(rootAppdataPath))
            {
                LogService.LogRequest("FFMPEG_PATH", $"Найден FFmpeg (root): {rootAppdataPath}");
                return rootAppdataPath;
            }
        }

        LogService.LogError("FFMPEG_PATH: ffmpeg.exe не найден", null);
        return string.Empty;
    }

    /// <summary>
    /// Converts an audio file (WebM, M4A, etc.) to MP3 format
    /// </summary>
    public async Task<string?> ConvertToMp3Async(string inputFilePath, string? outputFilePath = null)
    {
        if (string.IsNullOrWhiteSpace(inputFilePath) || !File.Exists(inputFilePath))
        {
            LogService.LogError("ConvertToMp3Async: входной файл не найден", null);
            return null;
        }

        var ffmpegPath = GetFfmpegPath();
        if (string.IsNullOrEmpty(ffmpegPath) || !File.Exists(ffmpegPath))
        {
            LogService.LogError("ConvertToMp3Async: ffmpeg.exe не найден", null);
            return null;
        }

        // Always generate a unique output path to avoid conflicts with input file
        var directory = Path.GetDirectoryName(inputFilePath) ?? Path.GetTempPath();
        var uniqueFileName = $"{Guid.NewGuid()}.mp3";
        var generatedOutputPath = Path.Combine(directory, uniqueFileName);
        
        // Use provided output path only if it's different from input
        if (!string.IsNullOrWhiteSpace(outputFilePath))
        {
            var inputFullPath = Path.GetFullPath(inputFilePath);
            var outputFullPath = Path.GetFullPath(outputFilePath);
            if (inputFullPath.Equals(outputFullPath, StringComparison.OrdinalIgnoreCase))
            {
                // Output same as input - use generated unique path
                outputFilePath = generatedOutputPath;
            }
            // else use provided outputFilePath
        }
        else
        {
            // No output path provided - use generated unique path
            outputFilePath = generatedOutputPath;
        }

        var startTime = DateTime.UtcNow;
        LogService.LogRequest("FFMPEG_CONVERT", $"Конвертация {Path.GetFileName(inputFilePath)} в MP3");

        try
        {
            var processStartInfo = new ProcessStartInfo
            {
                FileName = ffmpegPath,
                Arguments = $"-i \"{inputFilePath}\" -codec:a libmp3lame -q:a 2 \"{outputFilePath}\" -y", // -y overwrites output file
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var ffmpegProcess = new Process { StartInfo = processStartInfo };

            var errorOutput = new System.Text.StringBuilder();
            ffmpegProcess.ErrorDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    errorOutput.AppendLine(e.Data);
                }
            };

            if (!ffmpegProcess.Start())
            {
                LogService.LogError("FFMPEG: ошибка запуска процесса", null);
                return null;
            }

            ffmpegProcess.BeginErrorReadLine();
            await ffmpegProcess.WaitForExitAsync();

            var duration = DateTime.UtcNow - startTime;

            if (ffmpegProcess.ExitCode != 0)
            {
                LogService.LogError($"FFMPEG: конвертация не удалась (код выхода: {ffmpegProcess.ExitCode})", null);
                if (errorOutput.Length > 0)
                {
                    LogService.LogError($"FFMPEG ошибка: {errorOutput.ToString()}", null);
                }
                return null;
            }

            if (!File.Exists(outputFilePath))
            {
                LogService.LogError("FFMPEG: выходной файл не создан", null);
                return null;
            }

            var outputSize = new FileInfo(outputFilePath).Length;
            LogService.LogResponse("FFMPEG_CONVERT", Path.GetFileName(inputFilePath), 200, $"Конвертация завершена за {duration.TotalSeconds:F1}с (размер: {outputSize / 1024.0 / 1024.0:F2} MB)", duration);

            return outputFilePath;
        }
        catch (Exception ex)
        {
            LogService.LogError($"FFMPEG: ошибка при конвертации: {ex.Message}", ex);
            return null;
        }
    }

    /// <summary>
    /// Checks if FFmpeg is available
    /// </summary>
    public bool IsAvailable()
    {
        var ffmpegPath = GetFfmpegPath();
        return !string.IsNullOrEmpty(ffmpegPath) && File.Exists(ffmpegPath);
    }
}

