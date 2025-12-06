using System.Text.Json.Serialization;

namespace SonarDistributorApp.Models.DTOs;

public class UpdateVisibilityStateDTO
{
    [JsonPropertyName("visibilityStatusId")]
    public int VisibilityStatusId { get; set; }

    [JsonPropertyName("setPublicOn")]
    public DateTime? SetPublicOn { get; set; }
}

