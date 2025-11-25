using Microsoft.Extensions.Configuration;
using SpotifyAPI.Web;

namespace SonarDistributorApp.Services;

public class SpotifyService
{
    private readonly IConfiguration _configuration;
    private readonly bool _supportSpotify;

    public SpotifyService(IConfiguration configuration)
    {
        _configuration = configuration;
        _supportSpotify = bool.Parse(_configuration["SpotifySettings:Enabled"] ?? "false");
    }

    public bool IsEnabled => _supportSpotify;

    public async Task<SpotifyClient> GetClientAsync()
    {
        if (!_supportSpotify)
            throw new InvalidOperationException("Spotify is not enabled");

        var clientId = _configuration["SpotifySettings:ClientId"];
        var clientSecret = _configuration["SpotifySettings:ClientSecret"];

        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            throw new InvalidOperationException("Spotify ClientId or ClientSecret is not configured");

        var config = SpotifyClientConfig.CreateDefault();
        var request = new ClientCredentialsRequest(clientId, clientSecret);
        var response = await new OAuthClient(config).RequestToken(request);
        return new SpotifyClient(config.WithToken(response.AccessToken));
    }
}

