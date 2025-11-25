using System.Text.Json.Serialization;

namespace SonarDistributorApp.Models.DTOs;

public class AlbumResponseDTO
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("coverId")]
    public int CoverId { get; set; }

    [JsonPropertyName("distributorName")]
    public string DistributorName { get; set; } = string.Empty;

    [JsonPropertyName("trackCount")]
    public int TrackCount { get; set; }

    [JsonPropertyName("authors")]
    public List<AuthorDTO> Authors { get; set; } = new();
}

