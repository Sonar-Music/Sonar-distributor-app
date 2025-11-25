using System.Text.Json.Serialization;

namespace SonarDistributorApp.Models.DTOs;

public class RefreshTokenResponse
{
    [JsonPropertyName("newAccessToken")]
    public string NewAccessToken { get; set; } = string.Empty;

    [JsonPropertyName("refreshToken")]
    public string RefreshToken { get; set; } = string.Empty;
}

