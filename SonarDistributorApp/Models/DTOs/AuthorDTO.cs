using System.Text.Json.Serialization;

namespace SonarDistributorApp.Models.DTOs;

public class AuthorDTO
{
    [JsonPropertyName("pseudonym")]
    public string Pseudonym { get; set; } = string.Empty;

    [JsonPropertyName("artistId")]
    public int? ArtistId { get; set; }
}

