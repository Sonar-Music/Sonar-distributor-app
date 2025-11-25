using System.Text.Json.Serialization;

namespace SonarDistributorApp.Models.DTOs;

public class NonSensetiveUserDTO
{
    [JsonPropertyName("firstName")]
    public string FirstName { get; set; } = string.Empty;

    [JsonPropertyName("lastName")]
    public string LastName { get; set; } = string.Empty;

    [JsonPropertyName("dateOfBirth")]
    public DateOnly DateOfBirth { get; set; }

    [JsonPropertyName("login")]
    public string Login { get; set; } = string.Empty;

    [JsonPropertyName("biography")]
    public string? Biography { get; set; }

    [JsonPropertyName("publicIdentifier")]
    public string PublicIdentifier { get; set; } = string.Empty;

    [JsonPropertyName("registrationDate")]
    public DateTime RegistrationDate { get; set; }

    [JsonPropertyName("availableCurrency")]
    public int AvailableCurrency { get; set; }

    [JsonPropertyName("avatarImageId")]
    public int AvatarImageId { get; set; }

    [JsonPropertyName("accessFeatures")]
    public List<AccessFeatureDTO> AccessFeatures { get; set; } = new();
}

