using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Jellyfin.Plugin.TopCharts.Models;

namespace Jellyfin.Plugin.TopCharts.Services;

/// <summary>
/// Calls the administrator-configured Seerr instance. Credentials are only sent in the
/// X-Api-Key header and are never included in returned messages or logs.
/// </summary>
public sealed class SeerrClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly ConcurrentDictionary<string, (DateTimeOffset ExpiresAt, string? Url)> PosterCache = new(StringComparer.Ordinal);

    /// <summary>
    /// Looks up a matching poster through the configured Seerr instance without exposing its API key to the client.
    /// </summary>
    public async Task<string?> GetPosterUrlAsync(
        string baseUrl,
        string apiKey,
        string title,
        string mediaType,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(baseUrl)
            || string.IsNullOrWhiteSpace(apiKey)
            || string.IsNullOrWhiteSpace(title)
            || mediaType is not ("movie" or "tv"))
        {
            return null;
        }

        var cacheKey = $"{baseUrl.TrimEnd('/')}|{mediaType}|{Normalize(title)}";
        if (PosterCache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAt > DateTimeOffset.UtcNow)
        {
            return cached.Url;
        }

        try
        {
            var apiBase = BuildApiBase(baseUrl);
            using var request = CreateRequest(HttpMethod.Get,
                new Uri(apiBase, $"search?query={Uri.EscapeDataString(title)}"), apiKey);
            using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (!document.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var normalizedTitle = Normalize(title);
            var match = results.EnumerateArray()
                .Where(item => string.Equals(ReadString(item, "mediaType"), mediaType, StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault(item => Normalize(ReadString(item, mediaType == "movie" ? "title" : "name")) == normalizedTitle);

            var posterPath = match.ValueKind == JsonValueKind.Object ? ReadString(match, "posterPath") : null;
            string? posterUrl = null;
            if (!string.IsNullOrWhiteSpace(posterPath)
                && posterPath.StartsWith("/", StringComparison.Ordinal)
                && !posterPath.StartsWith("//", StringComparison.Ordinal)
                && !posterPath.Any(char.IsControl))
            {
                posterUrl = "https://image.tmdb.org/t/p/w342" + posterPath;
            }

            PosterCache[cacheKey] = (DateTimeOffset.UtcNow.AddHours(6), posterUrl);
            return posterUrl;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// Finds an exact title and creates a request only when Seerr does not already track it.
    /// </summary>
    public async Task<SeerrRequestResult> RequestAsync(
        string baseUrl,
        string apiKey,
        SeerrRequestInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        ArgumentNullException.ThrowIfNull(input);

        if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Length > 200)
        {
            return new SeerrRequestResult("invalid_input", Message: "A valid title is required.");
        }

        var mediaType = input.MediaType.Trim().ToLowerInvariant();
        if (mediaType is not ("movie" or "tv"))
        {
            return new SeerrRequestResult("invalid_input", Message: "Media type must be movie or tv.");
        }

        if (input.Year is < 1870 or > 2100)
        {
            return new SeerrRequestResult("invalid_input", Message: "The production year is invalid.");
        }

        var apiBase = BuildApiBase(baseUrl);
        using var searchRequest = CreateRequest(HttpMethod.Get,
            new Uri(apiBase, $"search?query={Uri.EscapeDataString(input.Title)}"), apiKey);
        using var searchResponse = await httpClient.SendAsync(searchRequest, cancellationToken).ConfigureAwait(false);

        if (searchResponse.StatusCode == HttpStatusCode.Unauthorized)
        {
            return new SeerrRequestResult("authentication_failed", Message: "Seerr rejected the API key.");
        }

        if (searchResponse.StatusCode == HttpStatusCode.Forbidden)
        {
            return new SeerrRequestResult("permission_denied", Message: "The configured Seerr account cannot submit requests.");
        }

        searchResponse.EnsureSuccessStatusCode();
        await using var searchStream = await searchResponse.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var searchDocument = await JsonDocument.ParseAsync(searchStream, cancellationToken: cancellationToken).ConfigureAwait(false);

        if (!searchDocument.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            return new SeerrRequestResult("invalid_response", Message: "Seerr returned an unexpected search response.");
        }

        var normalizedTitle = Normalize(input.Title);
        var matches = results.EnumerateArray()
            .Where(item => string.Equals(ReadString(item, "mediaType"), mediaType, StringComparison.OrdinalIgnoreCase))
            .Where(item => Normalize(ReadString(item, mediaType == "movie" ? "title" : "name")) == normalizedTitle)
            .Where(item => input.Year is null || ReadYear(item, mediaType) == input.Year)
            .ToArray();

        if (matches.Length == 0)
        {
            return new SeerrRequestResult("not_found", Message: "No exact title match was found in Seerr. No request was created.");
        }

        if (matches.Length > 1)
        {
            return new SeerrRequestResult("ambiguous", Message: "Several exact matches were found. Add the production year and try again.");
        }

        var match = matches[0];
        if (!match.TryGetProperty("id", out var idElement) || !idElement.TryGetInt64(out var mediaId))
        {
            return new SeerrRequestResult("invalid_response", Message: "Seerr did not return a valid media identifier.");
        }

        if (match.TryGetProperty("mediaInfo", out var mediaInfo) && mediaInfo.ValueKind == JsonValueKind.Object)
        {
            var mediaStatus = ReadInt(mediaInfo, "status");
            if (mediaStatus == 5)
            {
                return new SeerrRequestResult("already_available", Message: "This title is already marked as available in Seerr.");
            }

            if (mediaStatus is 2 or 3 or 4)
            {
                return new SeerrRequestResult("already_requested", Message: "This title is already pending, processing or partially available in Seerr.");
            }

            if (mediaInfo.TryGetProperty("requests", out var existingRequests) && existingRequests.ValueKind == JsonValueKind.Array)
            {
                var hasActiveRequest = existingRequests.EnumerateArray()
                    .Any(request => ReadInt(request, "status") is 1 or 2);
                if (hasActiveRequest)
                {
                    return new SeerrRequestResult("already_requested", Message: "A request for this title already exists in Seerr.");
                }
            }
        }

        var requestBody = mediaType == "tv"
            ? JsonSerializer.Serialize(new { mediaType, mediaId, seasons = "all", is4k = false }, JsonOptions)
            : JsonSerializer.Serialize(new { mediaType, mediaId, is4k = false }, JsonOptions);

        using var createRequest = CreateRequest(HttpMethod.Post, new Uri(apiBase, "request"), apiKey);
        createRequest.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");
        using var createResponse = await httpClient.SendAsync(createRequest, cancellationToken).ConfigureAwait(false);

        if (createResponse.StatusCode == HttpStatusCode.Unauthorized)
        {
            return new SeerrRequestResult("authentication_failed", Message: "Seerr rejected the API key.");
        }

        if (createResponse.StatusCode == HttpStatusCode.Forbidden)
        {
            return new SeerrRequestResult("permission_denied", Message: "The configured Seerr account cannot submit requests.");
        }

        if (createResponse.StatusCode == HttpStatusCode.Conflict)
        {
            return new SeerrRequestResult("already_requested", Message: "Seerr reports that this title already has a request.");
        }

        createResponse.EnsureSuccessStatusCode();
        await using var createStream = await createResponse.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var createDocument = await JsonDocument.ParseAsync(createStream, cancellationToken: cancellationToken).ConfigureAwait(false);
        var requestId = createDocument.RootElement.TryGetProperty("id", out var requestIdElement)
            && requestIdElement.TryGetInt64(out var parsedRequestId)
                ? parsedRequestId
                : (long?)null;

        return new SeerrRequestResult("requested", requestId, "The request was sent to Seerr.");
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, Uri uri, string apiKey)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.TryAddWithoutValidation("X-Api-Key", apiKey);
        return request;
    }

    private static Uri BuildApiBase(string value)
    {
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var configured)
            || (configured.Scheme != Uri.UriSchemeHttps && configured.Scheme != Uri.UriSchemeHttp)
            || !string.IsNullOrEmpty(configured.UserInfo)
            || !string.IsNullOrEmpty(configured.Query)
            || !string.IsNullOrEmpty(configured.Fragment))
        {
            throw new ArgumentException("The Seerr URL must be an absolute HTTP or HTTPS URL without credentials, query parameters or fragments.");
        }

        var path = configured.AbsolutePath.TrimEnd('/');
        if (!path.EndsWith("/api/v1", StringComparison.OrdinalIgnoreCase))
        {
            path += "/api/v1";
        }

        return new UriBuilder(configured)
        {
            Path = path + "/",
            Query = string.Empty,
            Fragment = string.Empty
        }.Uri;
    }

    private static string? ReadString(JsonElement element, string property)
        => element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static int? ReadYear(JsonElement element, string mediaType)
    {
        var date = ReadString(element, mediaType == "movie" ? "releaseDate" : "firstAirDate");
        return DateOnly.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed.Year
            : null;
    }

    private static int ReadInt(JsonElement element, string property)
        => element.TryGetProperty(property, out var value) && value.TryGetInt32(out var number) ? number : 0;

    private static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var character in value.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
    }
}
