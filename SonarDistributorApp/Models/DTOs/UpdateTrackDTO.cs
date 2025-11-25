using System.Text.Json.Serialization;

namespace SonarDistributorApp.Models.DTOs;

public class UpdateTrackDTO
{
    [JsonPropertyName("title")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Title { get; set; }

    [JsonPropertyName("isExplicit")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? IsExplicit { get; set; }

    [JsonPropertyName("drivingDisturbingNoises")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? DrivingDisturbingNoises { get; set; }

    [JsonPropertyName("artists")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Artists { get; set; }
}
