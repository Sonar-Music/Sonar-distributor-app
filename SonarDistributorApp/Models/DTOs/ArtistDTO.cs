using System.Text.Json.Serialization;

namespace SonarDistributorApp.Models.DTOs;

public class ArtistDTO
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}

