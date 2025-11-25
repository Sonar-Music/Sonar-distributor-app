using System;

namespace SonarDistributorApp.Services;

public static class LogService
{
    public static void LogRequest(string method, string endpoint, string? requestBody = null)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"[{timestamp}] REQUEST: {method} {endpoint}");
        if (!string.IsNullOrEmpty(requestBody))
        {
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine($"  Body: {requestBody}");
        }
        Console.ResetColor();
    }

    public static void LogResponse(string method, string endpoint, int statusCode, string? responseBody = null, TimeSpan? duration = null)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        var durationStr = duration.HasValue ? $" ({duration.Value.TotalMilliseconds:F0}ms)" : "";
        
        if (statusCode >= 200 && statusCode < 300)
        {
            Console.ForegroundColor = ConsoleColor.Blue;
            Console.WriteLine($"[{timestamp}] RESPONSE: {method} {endpoint} → {statusCode}{durationStr}");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[{timestamp}] ERROR: {method} {endpoint} → {statusCode}{durationStr}");
        }
        
        if (!string.IsNullOrEmpty(responseBody))
        {
            Console.ForegroundColor = ConsoleColor.Gray;
            // Ограничиваем длину ответа для читаемости
            var preview = responseBody.Length > 500 ? responseBody.Substring(0, 500) + "..." : responseBody;
            Console.WriteLine($"  Body: {preview}");
        }
        Console.ResetColor();
    }

    public static void LogError(string message, Exception? exception = null)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"[{timestamp}] ERROR: {message}");
        if (exception != null)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  Exception: {exception}");
        }
        Console.ResetColor();
    }
}

