using System.Text.Json.Serialization;

namespace SonarDistributorApp.Models.DTOs;

public class VisibilityStateDTO
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("statusId")]
    public int StatusId { get; set; }

    [JsonPropertyName("statusName")]
    public string StatusName { get; set; } = string.Empty;

    [JsonPropertyName("setPublicOn")]
    public DateTime? SetPublicOn { get; set; }
}

