namespace SonarDistributorApp.Models.DTOs;

public class FoundTrackDTO
{
    public string Name { get; set; } = string.Empty;
    
    public string AuthorName { get; set; } = string.Empty;
    
    public double? Duration { get; set; }
    
    public string? Link { get; set; }
}

