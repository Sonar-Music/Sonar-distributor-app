namespace SonarDistributorApp.Models.DTOs;

public class PlaylistMetadataDTO
{
    public string Name { get; set; } = string.Empty;
    
    public string? CoverImageUrl { get; set; }
    
    public List<FoundTrackDTO> Tracks { get; set; } = new();
    
    public List<string> Authors { get; set; } = new();
}

