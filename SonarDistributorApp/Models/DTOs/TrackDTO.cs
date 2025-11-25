using System.Text.Json.Serialization;

namespace SonarDistributorApp.Models.DTOs;

public class TrackDTO
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("durationInSeconds")]
    public int DurationInSeconds { get; set; }

    [JsonPropertyName("isExplicit")]
    public bool IsExplicit { get; set; }

    [JsonPropertyName("drivingDisturbingNoises")]
    public bool DrivingDisturbingNoises { get; set; }

    [JsonPropertyName("coverId")]
    public int CoverId { get; set; }

    [JsonPropertyName("audioFileId")]
    public int AudioFileId { get; set; }

    [JsonPropertyName("artists")]
    public List<AuthorDTO> Artists { get; set; } = new();
}

