using System.Net.Http;
using System.Text.RegularExpressions;

namespace TransparentYouTubeChatOverlay;

public record ResolveResult(bool Success, string Url, string? VideoId, string Message);

public static partial class YouTubeResolver
{
    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = true,
            AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
        };
        var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(12)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9");
        return client;
    }

    public static string BuildPopoutChatUrl(string videoId) =>
        $"https://www.youtube.com/live_chat?is_popout=1&v={Uri.EscapeDataString(videoId)}&dark_theme=1";

    public static async Task<ResolveResult> ResolveAsync(string rawInput, CancellationToken ct = default)
    {
        string input = rawInput.Trim();
        if (string.IsNullOrWhiteSpace(input))
        {
            return new ResolveResult(false, string.Empty, null, "Enter a YouTube stream URL, Video ID, or @ChannelHandle in Settings.");
        }

        // 1. Direct video ID (11 chars)
        if (VideoIdOnlyRegex().IsMatch(input))
        {
            return new ResolveResult(true, BuildPopoutChatUrl(input), input, $"Loaded video {input}");
        }

        // 2. Try extracting video ID from watch / live / live_chat / youtu.be URLs
        string? directVideoId = TryExtractVideoId(input);
        if (!string.IsNullOrEmpty(directVideoId))
        {
            return new ResolveResult(true, BuildPopoutChatUrl(directVideoId), directVideoId, $"Loaded video {directVideoId}");
        }

        // 3. Channel handle, channel ID, or channel URL -> resolve /live endpoint
        string? livePageUrl = BuildChannelLiveUrl(input);
        if (livePageUrl is null)
        {
            return new ResolveResult(false, string.Empty, null, "Could not recognize YouTube URL, Video ID, or @ChannelHandle.");
        }

        try
        {
            using var response = await Http.GetAsync(livePageUrl, ct);
            if (!response.IsSuccessStatusCode)
            {
                return new ResolveResult(false, string.Empty, null, $"YouTube returned HTTP {(int)response.StatusCode} for {livePageUrl}.");
            }

            string html = await response.Content.ReadAsStringAsync(ct);

            // Check canonical URL first: <link rel="canonical" href="https://www.youtube.com/watch?v=VIDEO_ID">
            var canonicalMatch = CanonicalWatchRegex().Match(html);
            if (canonicalMatch.Success)
            {
                string vid = canonicalMatch.Groups[1].Value;
                return new ResolveResult(true, BuildPopoutChatUrl(vid), vid, $"Resolved live stream: {vid}");
            }

            // Fallback: check ytInitialPlayerResponse for an active live videoId
            if (html.Contains("\"isLive\":true", StringComparison.Ordinal) ||
                html.Contains("\"isLiveNow\":true", StringComparison.Ordinal))
            {
                var vidMatch = JsonVideoIdRegex().Match(html);
                if (vidMatch.Success)
                {
                    string vid = vidMatch.Groups[1].Value;
                    return new ResolveResult(true, BuildPopoutChatUrl(vid), vid, $"Resolved live stream: {vid}");
                }
            }

            return new ResolveResult(false, string.Empty, null, $"Channel does not appear to be live right now ({livePageUrl}).");
        }
        catch (TaskCanceledException)
        {
            return new ResolveResult(false, string.Empty, null, "Timed out while checking YouTube channel live status.");
        }
        catch (Exception ex)
        {
            return new ResolveResult(false, string.Empty, null, $"Failed to resolve channel: {ex.Message}");
        }
    }

    public static string? TryExtractVideoId(string input)
    {
        var watchMatch = WatchQueryRegex().Match(input);
        if (watchMatch.Success) return watchMatch.Groups[1].Value;

        var shortMatch = ShortUrlRegex().Match(input);
        if (shortMatch.Success) return shortMatch.Groups[1].Value;

        var livePathMatch = LivePathRegex().Match(input);
        if (livePathMatch.Success) return livePathMatch.Groups[1].Value;

        var embedMatch = EmbedPathRegex().Match(input);
        if (embedMatch.Success) return embedMatch.Groups[1].Value;

        return null;
    }

    private static string? BuildChannelLiveUrl(string input)
    {
        // @Handle directly
        if (input.StartsWith('@'))
        {
            string handle = input.TrimEnd('/');
            return $"https://www.youtube.com/{handle}/live";
        }

        // UC... channel ID directly
        if (ChannelIdOnlyRegex().IsMatch(input))
        {
            return $"https://www.youtube.com/channel/{input}/live";
        }

        // Full YouTube channel URL
        if (Uri.TryCreate(input, UriKind.Absolute, out var uri) &&
            (uri.Host.EndsWith("youtube.com", StringComparison.OrdinalIgnoreCase) ||
             uri.Host.EndsWith("youtu.be", StringComparison.OrdinalIgnoreCase)))
        {
            string path = uri.AbsolutePath.TrimEnd('/');
            if (path.EndsWith("/live", StringComparison.OrdinalIgnoreCase))
            {
                return $"https://www.youtube.com{path}";
            }
            if (path.StartsWith("/@", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/channel/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/c/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/user/", StringComparison.OrdinalIgnoreCase))
            {
                return $"https://www.youtube.com{path}/live";
            }
        }

        // Plain channel handle without @ (e.g. "LofiGirl")
        if (PlainHandleRegex().IsMatch(input))
        {
            return $"https://www.youtube.com/@{input}/live";
        }

        return null;
    }

    [GeneratedRegex(@"^[A-Za-z0-9_-]{11}$")]
    private static partial Regex VideoIdOnlyRegex();

    [GeneratedRegex(@"^UC[A-Za-z0-9_-]{22}$")]
    private static partial Regex ChannelIdOnlyRegex();

    [GeneratedRegex(@"^[A-Za-z0-9._-]{3,30}$")]
    private static partial Regex PlainHandleRegex();

    [GeneratedRegex(@"[?&]v=([A-Za-z0-9_-]{11})")]
    private static partial Regex WatchQueryRegex();

    [GeneratedRegex(@"youtu\.be/([A-Za-z0-9_-]{11})", RegexOptions.IgnoreCase)]
    private static partial Regex ShortUrlRegex();

    [GeneratedRegex(@"youtube\.com/live/([A-Za-z0-9_-]{11})", RegexOptions.IgnoreCase)]
    private static partial Regex LivePathRegex();

    [GeneratedRegex(@"youtube\.com/embed/([A-Za-z0-9_-]{11})", RegexOptions.IgnoreCase)]
    private static partial Regex EmbedPathRegex();

    [GeneratedRegex(@"<link\s+rel=""canonical""\s+href=""https://www\.youtube\.com/watch\?v=([A-Za-z0-9_-]{11})""", RegexOptions.IgnoreCase)]
    private static partial Regex CanonicalWatchRegex();

    [GeneratedRegex(@"""videoId""\s*:\s*""([A-Za-z0-9_-]{11})""")]
    private static partial Regex JsonVideoIdRegex();
}
