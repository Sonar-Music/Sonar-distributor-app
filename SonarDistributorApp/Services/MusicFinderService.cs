using SonarDistributorApp.Models.DTOs;
using SpotifyAPI.Web;
using YoutubeExplode;
using YoutubeExplode.Playlists;
using YoutubeExplode.Search;
using YoutubeExplode.Videos;

namespace SonarDistributorApp.Services;

public class MusicFinderService
{
    private readonly YoutubeClient _youtubeClient = new();
    private readonly SpotifyService _spotifyService;
    private bool _supportSpotify => _spotifyService.IsEnabled;

    public MusicFinderService(SpotifyService spotifyService)
    {
        _spotifyService = spotifyService;
    }

    public async Task<List<FoundTrackDTO>?> FindAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            LogService.LogError("FindAsync: пустой запрос");
            return null;
        }

        LogService.LogRequest("FIND_TRACKS", query);

        try
        {
            List<FoundTrackDTO>? result = null;
            var startTime = DateTime.UtcNow;

            if (query.Contains("https://www.youtube.com/watch") || query.Contains("youtu.be/"))
            {
                LogService.LogRequest("FIND_YOUTUBE_VIDEO", query);
                result = await FindYouTubeVideoAsync(query);
            }
            else if (query.Contains("https://www.youtube.com/playlist") || query.Contains("youtube.com/playlist"))
            {
                LogService.LogRequest("FIND_YOUTUBE_PLAYLIST", query);
                result = await FindYouTubePlaylistAsync(query);
            }
            else if (query.Contains("spotify.com/") || query.Contains(".spotify.com/"))
            {
                // Normalize Spotify URL
                if (!query.StartsWith("http"))
                {
                    query = "https://" + query.TrimStart('.');
                }
                LogService.LogRequest("FIND_SPOTIFY", query);
                result = await FindOnSpotifyAsync(query);
            }
            else
            {
                LogService.LogRequest("FIND_BY_SEARCH", query);
                result = await FindBySearchQueryAsync(query);
            }

            var duration = DateTime.UtcNow - startTime;
            var count = result?.Count ?? 0;
            LogService.LogResponse("FIND_TRACKS", query, count > 0 ? 200 : 404, $"Найдено треков: {count}", duration);

            return result;
        }
        catch (Exception ex)
        {
            LogService.LogError($"FindAsync ошибка для '{query}': {ex.Message}", ex);
            throw;
        }
    }

    private async Task<List<FoundTrackDTO>?> FindYouTubeVideoAsync(string query)
    {
        try
        {
            var startTime = DateTime.UtcNow;
            var videoId = VideoId.Parse(query);
            var video = await _youtubeClient.Videos.GetAsync(videoId);
            var duration = DateTime.UtcNow - startTime;

            var result = new List<FoundTrackDTO>
            {
                new() {
                    Link = video.Url,
                    Name = video.Title,
                    AuthorName = video.Author.ChannelTitle,
                    Duration = video.Duration?.TotalSeconds ?? 0
                }
            };

            LogService.LogResponse("FIND_YOUTUBE_VIDEO", query, 200, $"Найдено: {video.Title}", duration);
            return result;
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка при поиске YouTube видео '{query}': {ex.Message}", ex);
            throw new Exception($"Ошибка при поиске YouTube видео: {ex.Message}", ex);
        }
    }

    private async Task<List<FoundTrackDTO>?> FindYouTubePlaylistAsync(string query)
    {
        try
        {
            var startTime = DateTime.UtcNow;
            var playlistId = PlaylistId.Parse(query);
            var videos = _youtubeClient.Playlists.GetVideosAsync(playlistId);

            var result = new List<FoundTrackDTO>();
            var count = 0;
            await foreach (var video in videos)
            {
                result.Add(new FoundTrackDTO
                {
                    Link = video.Url,
                    Name = video.Title,
                    AuthorName = video.Author.ChannelTitle,
                    Duration = video.Duration?.TotalSeconds ?? 0
                });
                count++;
            }

            var duration = DateTime.UtcNow - startTime;
            LogService.LogResponse("FIND_YOUTUBE_PLAYLIST", query, 200, $"Найдено треков: {count}", duration);
            return result;
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка при поиске YouTube плейлиста '{query}': {ex.Message}", ex);
            throw new Exception($"Ошибка при поиске YouTube плейлиста: {ex.Message}", ex);
        }
    }

    private async Task<List<FoundTrackDTO>?> FindOnSpotifyAsync(string query)
    {
        if (!_supportSpotify)
        {
            throw new InvalidOperationException("Spotify не включен в настройках. Установите SpotifySettings:Enabled в true в appsettings.json");
        }

        try
        {
            var spotify = await _spotifyService.GetClientAsync();
            var spotifyEntityId = query.Split('/').Last().Split("?")[0];

            if (query.Contains("track/"))
            {
                return await FindSpotifyTrackAsync(spotify, spotifyEntityId);
            }
            else if (query.Contains("playlist/"))
            {
                return await FindSpotifyPlaylistAsync(spotify, spotifyEntityId);
            }
            else
            {
                throw new ArgumentException($"Неподдерживаемый тип Spotify ссылки: {query}");
            }
        }
        catch (InvalidOperationException)
        {
            // Пробрасываем InvalidOperationException как есть (для Spotify не включен)
            throw;
        }
        catch (Exception ex)
        {
            throw new Exception($"Ошибка при поиске Spotify трека/плейлиста: {ex.Message}", ex);
        }
    }

    private async Task<List<FoundTrackDTO>?> FindSpotifyTrackAsync(SpotifyClient spotify, string trackId)
    {
        try
        {
            var startTime = DateTime.UtcNow;
            var track = await spotify.Tracks.Get(trackId);
            var searchQuery = $"{track.Name} - {track.Artists.First().Name}";

            LogService.LogRequest("FIND_SPOTIFY_TRACK", $"TrackId: {trackId}, Search: {searchQuery}");

            var youtubeResult = await FindBySearchQueryAsync(searchQuery);
            if (youtubeResult != null && youtubeResult.Any())
            {
                var result = youtubeResult.First();
                result.AuthorName = string.Join(", ", track.Artists.Select(a => a.Name));
                result.Name = track.Name;

                var duration = DateTime.UtcNow - startTime;
                LogService.LogResponse("FIND_SPOTIFY_TRACK", trackId, 200, $"Найден: {track.Name}", duration);
                return new List<FoundTrackDTO> { result };
            }

            var duration2 = DateTime.UtcNow - startTime;
            LogService.LogResponse("FIND_SPOTIFY_TRACK", trackId, 404, "Трек не найден на YouTube", duration2);
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка при поиске Spotify трека '{trackId}': {ex.Message}", ex);
            throw new Exception($"Ошибка при поиске Spotify трека: {ex.Message}", ex);
        }

        return null;
    }

    private async Task<List<FoundTrackDTO>?> FindSpotifyPlaylistAsync(SpotifyClient spotify, string playlistId)
    {
        try
        {
            var startTime = DateTime.UtcNow;
            LogService.LogRequest("FIND_SPOTIFY_PLAYLIST", $"PlaylistId: {playlistId}");

            var playlist = await spotify.Playlists.Get(playlistId);

            if (playlist.Tracks?.Items == null || !playlist.Tracks.Items.Any())
            {
                var duration = DateTime.UtcNow - startTime;
                LogService.LogResponse("FIND_SPOTIFY_PLAYLIST", playlistId, 200, "Плейлист пуст", duration);
                return new List<FoundTrackDTO>();
            }

            var result = new List<FoundTrackDTO>();
            var totalTracks = playlist.Tracks.Items.Count;
            var foundCount = 0;

            foreach (var trackItem in playlist.Tracks.Items)
            {
                if (trackItem.Track is FullTrack track)
                {
                    var searchQuery = $"{track.Name} - {track.Artists.First().Name}";
                    var youtubeResult = await FindBySearchQueryAsync(searchQuery);

                    if (youtubeResult != null && youtubeResult.Any())
                    {
                        var foundTrack = youtubeResult.First();
                        foundTrack.AuthorName = string.Join(", ", track.Artists.Select(a => a.Name));
                        foundTrack.Name = track.Name;
                        result.Add(foundTrack);
                        foundCount++;
                    }
                }
            }

            var duration2 = DateTime.UtcNow - startTime;
            LogService.LogResponse("FIND_SPOTIFY_PLAYLIST", playlistId, 200, $"Найдено: {foundCount}/{totalTracks}", duration2);
            return result;
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка при поиске Spotify плейлиста '{playlistId}': {ex.Message}", ex);
            throw new Exception($"Ошибка при поиске Spotify плейлиста: {ex.Message}", ex);
        }
    }

    private async Task<List<FoundTrackDTO>?> FindBySearchQueryAsync(string query)
    {
        try
        {
            var startTime = DateTime.UtcNow;
            var searchResults = _youtubeClient.Search.GetResultsAsync(query);
            ISearchResult? videoResult = null;

            await foreach (var searchResult in searchResults)
            {
                if (searchResult is VideoSearchResult)
                {
                    videoResult = searchResult;
                    break;
                }
            }

            if (videoResult == null)
            {
                var duration = DateTime.UtcNow - startTime;
                LogService.LogResponse("FIND_BY_SEARCH", query, 404, "Видео не найдено", duration);
                return null;
            }

            var videoId = VideoId.Parse(videoResult.Url);
            var video = await _youtubeClient.Videos.GetAsync(videoId);

            var duration2 = DateTime.UtcNow - startTime;
            LogService.LogResponse("FIND_BY_SEARCH", query, 200, $"Найдено: {video.Title}", duration2);

            return new List<FoundTrackDTO>
            {
                new() {
                    Link = video.Url,
                    Name = video.Title,
                    AuthorName = video.Author.ChannelTitle,
                    Duration = video.Duration?.TotalSeconds ?? 0
                }
            };
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка при поиске по запросу '{query}': {ex.Message}", ex);
            throw new Exception($"Ошибка при поиске по запросу: {ex.Message}", ex);
        }
    }

    public async Task<PlaylistMetadataDTO?> GetPlaylistMetadataAsync(string playlistUrl)
    {
        if (string.IsNullOrWhiteSpace(playlistUrl))
        {
            LogService.LogError("GetPlaylistMetadataAsync: пустой URL плейлиста", null);
            return null;
        }

        LogService.LogRequest("GET_PLAYLIST_METADATA", playlistUrl);
        var startTime = DateTime.UtcNow;

        try
        {
            PlaylistMetadataDTO? result = null;

            // Normalize Spotify URL
            if (playlistUrl.Contains("spotify.com/") || playlistUrl.Contains(".spotify.com/"))
            {
                if (!playlistUrl.StartsWith("http"))
                {
                    playlistUrl = "https://" + playlistUrl.TrimStart('.');
                }
            }

            if (playlistUrl.Contains("https://www.youtube.com/playlist") || playlistUrl.Contains("youtube.com/playlist"))
            {
                result = await GetYouTubePlaylistMetadataAsync(playlistUrl);
            }
            else if (playlistUrl.Contains("spotify.com/playlist/") || playlistUrl.Contains(".spotify.com/playlist/"))
            {
                result = await GetSpotifyPlaylistMetadataAsync(playlistUrl);
            }
            else if (playlistUrl.Contains("spotify.com/album/") || playlistUrl.Contains(".spotify.com/album/"))
            {
                result = await GetSpotifyAlbumMetadataAsync(playlistUrl);
            }
            else
            {
                throw new ArgumentException($"Неподдерживаемый тип плейлиста: {playlistUrl}");
            }

            var duration = DateTime.UtcNow - startTime;
            var trackCount = result?.Tracks.Count ?? 0;
            var authorCount = result?.Authors.Count ?? 0;
            LogService.LogResponse("GET_PLAYLIST_METADATA", playlistUrl, result != null ? 200 : 404,
                $"Метаданные получены: {result?.Name}, треков: {trackCount}, авторов: {authorCount}", duration);

            return result;
        }
        catch (Exception ex)
        {
            var duration = DateTime.UtcNow - startTime;
            LogService.LogError($"GetPlaylistMetadataAsync ошибка для '{playlistUrl}': {ex.Message}", ex);
            throw;
        }
    }

    private async Task<PlaylistMetadataDTO> GetYouTubePlaylistMetadataAsync(string playlistUrl)
    {
        try
        {
            var startTime = DateTime.UtcNow;
            var playlistId = PlaylistId.Parse(playlistUrl);
            var playlist = await _youtubeClient.Playlists.GetAsync(playlistId);

            // Get playlist videos
            var videos = _youtubeClient.Playlists.GetVideosAsync(playlistId);
            var tracks = new List<FoundTrackDTO>();
            var authorsSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            await foreach (var video in videos)
            {
                var track = new FoundTrackDTO
                {
                    Link = video.Url,
                    Name = video.Title,
                    AuthorName = video.Author.ChannelTitle,
                    Duration = video.Duration?.TotalSeconds ?? 0
                };
                tracks.Add(track);

                // Extract authors (may contain multiple authors separated by comma)
                if (!string.IsNullOrWhiteSpace(track.AuthorName))
                {
                    var authors = track.AuthorName.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    foreach (var author in authors)
                    {
                        if (!string.IsNullOrWhiteSpace(author))
                        {
                            authorsSet.Add(author);
                        }
                    }
                }
            }

            // Get cover image URL from playlist thumbnail or first video
            string? coverImageUrl = null;
            try
            {
                if (playlist.Thumbnails != null && playlist.Thumbnails.Any())
                {
                    // Get the first available thumbnail (usually highest quality)
                    coverImageUrl = playlist.Thumbnails.FirstOrDefault()?.Url;
                }
                else if (tracks.Any())
                {
                    // Try to get thumbnail from first video
                    var firstVideoId = VideoId.Parse(tracks[0].Link!);
                    var firstVideo = await _youtubeClient.Videos.GetAsync(firstVideoId);
                    if (firstVideo.Thumbnails != null && firstVideo.Thumbnails.Any())
                    {
                        // Get the first available thumbnail (usually highest quality)
                        coverImageUrl = firstVideo.Thumbnails.FirstOrDefault()?.Url;
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.LogError($"Ошибка при получении обложки YouTube плейлиста: {ex.Message}", ex);
            }

            var duration = DateTime.UtcNow - startTime;
            LogService.LogResponse("GET_YOUTUBE_PLAYLIST_METADATA", playlistUrl, 200,
                $"Получены метаданные: {playlist.Title}, треков: {tracks.Count}", duration);

            return new PlaylistMetadataDTO
            {
                Name = playlist.Title,
                CoverImageUrl = coverImageUrl,
                Tracks = tracks,
                Authors = authorsSet.ToList()
            };
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка при получении метаданных YouTube плейлиста '{playlistUrl}': {ex.Message}", ex);
            throw new Exception($"Ошибка при получении метаданных YouTube плейлиста: {ex.Message}", ex);
        }
    }

    private async Task<PlaylistMetadataDTO> GetSpotifyPlaylistMetadataAsync(string playlistUrl)
    {
        if (!_supportSpotify)
        {
            throw new InvalidOperationException("Spotify не включен в настройках. Установите SpotifySettings:Enabled в true в appsettings.json");
        }

        try
        {
            var startTime = DateTime.UtcNow;
            var spotify = await _spotifyService.GetClientAsync();
            var playlistId = playlistUrl.Split('/').Last().Split("?")[0];

            LogService.LogRequest("GET_SPOTIFY_PLAYLIST_METADATA", $"PlaylistId: {playlistId}");

            var playlist = await spotify.Playlists.Get(playlistId);

            if (playlist.Tracks?.Items == null || !playlist.Tracks.Items.Any())
            {
                var duration = DateTime.UtcNow - startTime;
                LogService.LogResponse("GET_SPOTIFY_PLAYLIST_METADATA", playlistId, 200, "Плейлист пуст", duration);
                return new PlaylistMetadataDTO
                {
                    Name = playlist.Name ?? "Unknown Playlist",
                    CoverImageUrl = playlist.Images?.FirstOrDefault()?.Url,
                    Tracks = new List<FoundTrackDTO>(),
                    Authors = new List<string>()
                };
            }

            var tracks = new List<FoundTrackDTO>();
            var authorsSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var totalTracks = playlist.Tracks.Items.Count;
            var foundCount = 0;

            foreach (var trackItem in playlist.Tracks.Items)
            {
                if (trackItem.Track is FullTrack track)
                {
                    var searchQuery = $"{track.Name} - {track.Artists.First().Name}";
                    var youtubeResult = await FindBySearchQueryAsync(searchQuery);

                    if (youtubeResult != null && youtubeResult.Any())
                    {
                        var foundTrack = youtubeResult.First();
                        foundTrack.AuthorName = string.Join(", ", track.Artists.Select(a => a.Name));
                        foundTrack.Name = track.Name;
                        tracks.Add(foundTrack);
                        foundCount++;

                        // Extract authors
                        foreach (var artist in track.Artists)
                        {
                            if (!string.IsNullOrWhiteSpace(artist.Name))
                            {
                                authorsSet.Add(artist.Name);
                            }
                        }
                    }
                }
            }

            // Get cover image URL (highest resolution)
            string? coverImageUrl = null;
            if (playlist.Images != null && playlist.Images.Any())
            {
                coverImageUrl = playlist.Images
                    .OrderByDescending(img => img.Height)
                    .FirstOrDefault()?.Url;
            }

            var duration2 = DateTime.UtcNow - startTime;
            LogService.LogResponse("GET_SPOTIFY_PLAYLIST_METADATA", playlistId, 200,
                $"Получены метаданные: {playlist.Name}, найдено треков: {foundCount}/{totalTracks}, авторов: {authorsSet.Count}", duration2);

            return new PlaylistMetadataDTO
            {
                Name = playlist.Name ?? "Unknown Playlist",
                CoverImageUrl = coverImageUrl,
                Tracks = tracks,
                Authors = authorsSet.ToList()
            };
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка при получении метаданных Spotify плейлиста '{playlistUrl}': {ex.Message}", ex);
            throw new Exception($"Ошибка при получении метаданных Spotify плейлиста: {ex.Message}", ex);
        }
    }

    private async Task<PlaylistMetadataDTO> GetSpotifyAlbumMetadataAsync(string albumUrl)
    {
        if (!_supportSpotify)
        {
            throw new InvalidOperationException("Spotify не включен в настройках. Установите SpotifySettings:Enabled в true в appsettings.json");
        }

        try
        {
            var startTime = DateTime.UtcNow;
            var spotify = await _spotifyService.GetClientAsync();
            var albumId = albumUrl.Split('/').Last().Split("?")[0];

            LogService.LogRequest("GET_SPOTIFY_ALBUM_METADATA", $"AlbumId: {albumId}");

            var album = await spotify.Albums.Get(albumId);

            if (album.Tracks?.Items == null || !album.Tracks.Items.Any())
            {
                var duration = DateTime.UtcNow - startTime;
                LogService.LogResponse("GET_SPOTIFY_ALBUM_METADATA", albumId, 200, "Альбом пуст", duration);
                return new PlaylistMetadataDTO
                {
                    Name = album.Name ?? "Unknown Album",
                    CoverImageUrl = album.Images?.OrderByDescending(img => img.Height).FirstOrDefault()?.Url,
                    Tracks = new List<FoundTrackDTO>(),
                    Authors = new List<string>()
                };
            }

            var tracks = new List<FoundTrackDTO>();
            var totalTracks = album.Tracks.Items.Count;
            var foundCount = 0;

            // Extract album authors (not from tracks, but from album itself)
            var authorsSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (album.Artists != null)
            {
                foreach (var artist in album.Artists)
                {
                    if (!string.IsNullOrWhiteSpace(artist.Name))
                    {
                        authorsSet.Add(artist.Name);
                    }
                }
            }

            foreach (var trackItem in album.Tracks.Items)
            {
                // Handle both SimpleTrack and FullTrack
                // In albums, tracks are usually SimpleTrack
                string? trackName = null;
                List<SpotifyAPI.Web.SimpleArtist>? artists = null;

                if (trackItem is SimpleTrack simpleTrack)
                {
                    trackName = simpleTrack.Name;
                    artists = simpleTrack.Artists;
                }
                //else if (trackItem is FullTrack fullTrack)
                //{
                //    trackName = fullTrack.Name;
                //    artists = fullTrack.Artists;
                //}

                if (trackName != null && artists != null && artists.Any())
                {
                    var searchQuery = $"{trackName} - {artists.First().Name}";
                    var youtubeResult = await FindBySearchQueryAsync(searchQuery);

                    if (youtubeResult != null && youtubeResult.Any())
                    {
                        var foundTrack = youtubeResult.First();
                        foundTrack.AuthorName = string.Join(", ", artists.Select(a => a.Name));
                        foundTrack.Name = trackName;
                        tracks.Add(foundTrack);
                        foundCount++;
                        
                        // Note: Track artists are NOT added to album authors
                        // Album authors come only from album.Artists
                    }
                }
            }

            // Get cover image URL (highest resolution)
            string? coverImageUrl = null;
            if (album.Images != null && album.Images.Any())
            {
                coverImageUrl = album.Images
                    .OrderByDescending(img => img.Height)
                    .FirstOrDefault()?.Url;
            }

            var duration2 = DateTime.UtcNow - startTime;
            LogService.LogResponse("GET_SPOTIFY_ALBUM_METADATA", albumId, 200,
                $"Получены метаданные: {album.Name}, найдено треков: {foundCount}/{totalTracks}, авторов: {authorsSet.Count}", duration2);

            return new PlaylistMetadataDTO
            {
                Name = album.Name ?? "Unknown Album",
                CoverImageUrl = coverImageUrl,
                Tracks = tracks,
                Authors = authorsSet.ToList()
            };
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка при получении метаданных Spotify альбома '{albumUrl}': {ex.Message}", ex);
            throw new Exception($"Ошибка при получении метаданных Spotify альбома: {ex.Message}", ex);
        }
    }
}

