using System.Text.Json.Serialization;

namespace SonarDistributorApp.Models.DTOs;

public class CursorPageDTO<T>
{
    [JsonPropertyName("items")]
    public IEnumerable<T> Items { get; set; } = new List<T>();

    [JsonPropertyName("nextCursor")]
    public string? NextCursor { get; set; }
}

