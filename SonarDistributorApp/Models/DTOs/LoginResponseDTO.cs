using System.Text.Json.Serialization;

namespace SonarDistributorApp.Models.DTOs;

public class LoginResponseDTO
{
    [JsonPropertyName("accessToken")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonPropertyName("refreshToken")]
    public string RefreshToken { get; set; } = string.Empty;

    [JsonPropertyName("sessionId")]
    public int SessionId { get; set; }
}

