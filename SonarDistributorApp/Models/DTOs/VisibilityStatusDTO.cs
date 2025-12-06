using System.Text.Json.Serialization;

namespace SonarDistributorApp.Models.DTOs;

public class VisibilityStatusDTO
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}

