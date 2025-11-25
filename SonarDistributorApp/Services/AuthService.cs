using SonarDistributorApp.Helpers;
using SonarDistributorApp.Models;
using SonarDistributorApp.Models.DTOs;

namespace SonarDistributorApp.Services;

public class AuthService
{
    private readonly ApiClient _apiClient;
    private string? _refreshToken;
    private int? _sessionId;

    public AuthService(ApiClient apiClient)
    {
        _apiClient = apiClient;
        LoadStoredTokens();
    }

    public bool IsAuthenticated => !string.IsNullOrEmpty(_apiClient.GetAccessToken()) && !string.IsNullOrEmpty(_refreshToken);

    public async Task<ApiResponse<LoginResponseDTO>> LoginAsync(string email, string password)
    {
        var response = await _apiClient.PostAsync<LoginResponseDTO>(
            $"/api/AuthDistributor/login?email={Uri.EscapeDataString(email)}&password={Uri.EscapeDataString(password)}");

        if (response.Success && response.Data != null)
        {
            _apiClient.SetAccessToken(response.Data.AccessToken);
            _refreshToken = response.Data.RefreshToken;
            _sessionId = response.Data.SessionId;
            
            TokenStorage.SaveTokens(response.Data.AccessToken, response.Data.RefreshToken, response.Data.SessionId);
        }

        return response;
    }

    public async Task<bool> RefreshTokenAsync()
    {
        if (string.IsNullOrEmpty(_refreshToken))
        {
            LoadStoredTokens();
        }

        if (string.IsNullOrEmpty(_refreshToken))
        {
            return false;
        }

        var response = await _apiClient.PostAsync<RefreshTokenResponse>(
            "/api/AuthDistributor/refresh-token",
            new { refreshToken = _refreshToken });

        if (response.Success && response.Data != null)
        {
            _apiClient.SetAccessToken(response.Data.NewAccessToken);
            _refreshToken = response.Data.RefreshToken;
            
            TokenStorage.SaveTokens(response.Data.NewAccessToken, response.Data.RefreshToken, _sessionId);
            return true;
        }

        return false;
    }

    public void Logout()
    {
        _apiClient.SetAccessToken(null);
        _refreshToken = null;
        _sessionId = null;
        TokenStorage.ClearTokens();
    }

    private void LoadStoredTokens()
    {
        var (accessToken, refreshToken, sessionId) = TokenStorage.LoadTokens();
        if (accessToken != null)
        {
            _apiClient.SetAccessToken(accessToken);
            _refreshToken = refreshToken;
            _sessionId = sessionId;
        }
    }
}


