using System.Text.Json.Serialization;

namespace SonarDistributorApp.Models.DTOs;

public class UserAdminDTO
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("userName")]
    public string UserName { get; set; } = string.Empty;

    [JsonPropertyName("firstName")]
    public string FirstName { get; set; } = string.Empty;

    [JsonPropertyName("lastName")]
    public string LastName { get; set; } = string.Empty;

    [JsonPropertyName("login")]
    public string Login { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("publicIdentifier")]
    public string PublicIdentifier { get; set; } = string.Empty;

    [JsonPropertyName("registrationDate")]
    public DateTime RegistrationDate { get; set; }

    [JsonPropertyName("emailConfirmed")]
    public bool EmailConfirmed { get; set; }

    [JsonPropertyName("enabled2FA")]
    public bool Enabled2FA { get; set; }

    [JsonPropertyName("availableCurrency")]
    public int AvailableCurrency { get; set; }

    [JsonPropertyName("avatarImageId")]
    public int AvatarImageId { get; set; }

    [JsonPropertyName("visibilityStateId")]
    public int VisibilityStateId { get; set; }

    [JsonPropertyName("subscriptionPackId")]
    public int? SubscriptionPackId { get; set; }

    [JsonPropertyName("userStateId")]
    public int UserStateId { get; set; }

    [JsonPropertyName("settingsId")]
    public int SettingsId { get; set; }

    [JsonPropertyName("inventoryId")]
    public int InventoryId { get; set; }

    [JsonPropertyName("libraryId")]
    public int LibraryId { get; set; }
}

