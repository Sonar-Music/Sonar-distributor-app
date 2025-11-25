using System.IO;
using System.IO.IsolatedStorage;

namespace SonarDistributorApp.Helpers;

public static class TokenStorage
{
    private const string AccessTokenKey = "AccessToken";
    private const string RefreshTokenKey = "RefreshToken";
    private const string SessionIdKey = "SessionId";

    public static void SaveTokens(string? accessToken, string? refreshToken, int? sessionId)
    {
        using var store = IsolatedStorageFile.GetUserStoreForAssembly();
        
        if (accessToken != null)
        {
            using var stream = store.OpenFile(AccessTokenKey, FileMode.Create);
            using var writer = new StreamWriter(stream);
            writer.Write(accessToken);
        }

        if (refreshToken != null)
        {
            using var stream = store.OpenFile(RefreshTokenKey, FileMode.Create);
            using var writer = new StreamWriter(stream);
            writer.Write(refreshToken);
        }

        if (sessionId.HasValue)
        {
            using var stream = store.OpenFile(SessionIdKey, FileMode.Create);
            using var writer = new StreamWriter(stream);
            writer.Write(sessionId.Value);
        }
    }

    public static (string? accessToken, string? refreshToken, int? sessionId) LoadTokens()
    {
        using var store = IsolatedStorageFile.GetUserStoreForAssembly();
        
        string? accessToken = null;
        string? refreshToken = null;
        int? sessionId = null;

        if (store.FileExists(AccessTokenKey))
        {
            using var stream = store.OpenFile(AccessTokenKey, FileMode.Open);
            using var reader = new StreamReader(stream);
            accessToken = reader.ReadToEnd();
        }

        if (store.FileExists(RefreshTokenKey))
        {
            using var stream = store.OpenFile(RefreshTokenKey, FileMode.Open);
            using var reader = new StreamReader(stream);
            refreshToken = reader.ReadToEnd();
        }

        if (store.FileExists(SessionIdKey))
        {
            using var stream = store.OpenFile(SessionIdKey, FileMode.Open);
            using var reader = new StreamReader(stream);
            if (int.TryParse(reader.ReadToEnd(), out var id))
            {
                sessionId = id;
            }
        }

        return (accessToken, refreshToken, sessionId);
    }

    public static void ClearTokens()
    {
        using var store = IsolatedStorageFile.GetUserStoreForAssembly();
        
        if (store.FileExists(AccessTokenKey))
            store.DeleteFile(AccessTokenKey);
        
        if (store.FileExists(RefreshTokenKey))
            store.DeleteFile(RefreshTokenKey);
        
        if (store.FileExists(SessionIdKey))
            store.DeleteFile(SessionIdKey);
    }
}

