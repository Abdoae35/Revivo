using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Revivo.Application.Vehicles;

namespace Revivo.Infrastructure.Images;

public sealed partial class WikipediaCarImageService(
    ICarCatalogService catalog,
    IHttpClientFactory clientFactory,
    IMemoryCache cache,
    ILogger<WikipediaCarImageService> logger) : IWikipediaCarImageService
{
    private const int MinImageWidthPx = 400;
    private const int RequestedThumbWidthPx = 960;

    private static readonly string[] ExcludedImageTerms =
    [
        "interior", "dashboard", "engine", "logo", "badge", "emblem", "icon", "diagram", ".svg"
    ];

    private static readonly string[] ExcludedArticleTerms =
    [
        "list of", "season", "championship", "grand prix"
    ];

    public async Task<CarImageResult> GetImageAsync(int modelId, int year, CancellationToken cancellationToken)
    {
        if (modelId <= 0) return new(CarImageStatus.ModelNotFound);
        if (year < 1886 || year > DateTime.UtcNow.Year + 1) return new(CarImageStatus.InvalidYear);

        var model = await catalog.GetModelForImageAsync(modelId, cancellationToken);
        if (model is null) return new(CarImageStatus.ModelNotFound);
        if (year < model.YearStart || year > model.YearEnd) return new(CarImageStatus.InvalidYear);

        var cacheKey = $"wiki-car-image:{modelId}:{year}:{model.Make}:{model.Model}";
        if (cache.TryGetValue(cacheKey, out CarImageResult? cached) && cached is not null) return cached;

        var hadTransientError = false;

        // Tier 1a: Exact Year + Make + Model on Wikimedia Commons
        var commonsQuery = Uri.EscapeDataString($"\"{year} {model.Make} {model.Model}\"");
        var commonsUrl = $"w/api.php?action=query&format=json&generator=search&gsrnamespace=6&gsrsearch={commonsQuery}&gsrlimit=6&prop=imageinfo&iiprop=url|size|extmetadata&iiurlwidth={RequestedThumbWidthPx}";
        var tier1a = await FetchAndMapAsync("WikimediaCommons", commonsUrl,
            root => MapCommonsSearchResponse(root, year, model.Make, model.Model), cancellationToken);
        if (tier1a.Status == CarImageStatus.RateLimited) return CacheAndReturn(cacheKey, tier1a);
        if (tier1a.Status == CarImageStatus.Found) return CacheAndReturn(cacheKey, tier1a);
        if (tier1a.Status == CarImageStatus.Unavailable) hadTransientError = true;

        // Tier 1b: English Wikipedia generation article search
        var genQuery = Uri.EscapeDataString($"\"{model.Make} {model.Model}\" {year}");
        var genUrl = $"w/api.php?action=query&format=json&generator=search&gsrsearch={genQuery}&gsrlimit=5&prop=pageimages|info&inprop=url&piprop=thumbnail&pithumbsize={RequestedThumbWidthPx}";
        var tier1b = await FetchAndMapAsync("Wikipedia", genUrl,
            root => MapWikipediaPagesResponse(root, title =>
                ContainsIgnoreCase(title, model.Make) &&
                ContainsIgnoreCase(title, model.Model) &&
                !ContainsAnyTerm(title, ExcludedArticleTerms)), cancellationToken);
        if (tier1b.Status == CarImageStatus.RateLimited) return CacheAndReturn(cacheKey, tier1b);
        if (tier1b.Status == CarImageStatus.Found) return CacheAndReturn(cacheKey, tier1b);
        if (tier1b.Status == CarImageStatus.Unavailable) hadTransientError = true;

        // Tier 2a: Canonical Wikipedia article with redirect resolution
        var canonicalTitle = Uri.EscapeDataString($"{model.Make} {model.Model}");
        var canonicalUrl = $"w/api.php?action=query&format=json&redirects=1&titles={canonicalTitle}&prop=pageimages|info&inprop=url&piprop=thumbnail&pithumbsize={RequestedThumbWidthPx}";
        var tier2a = await FetchAndMapAsync("Wikipedia", canonicalUrl,
            root => MapWikipediaPagesResponse(root, title => !ContainsAnyTerm(title, ExcludedArticleTerms)),
            cancellationToken);
        if (tier2a.Status == CarImageStatus.RateLimited) return CacheAndReturn(cacheKey, tier2a);
        if (tier2a.Status == CarImageStatus.Found) return CacheAndReturn(cacheKey, tier2a);
        if (tier2a.Status == CarImageStatus.Unavailable) hadTransientError = true;

        // Tier 2b: Fallback Wikipedia automobile search
        var autoQuery = Uri.EscapeDataString($"\"{model.Make} {model.Model}\" automobile");
        var autoUrl = $"w/api.php?action=query&format=json&generator=search&gsrsearch={autoQuery}&gsrlimit=3&prop=pageimages|info&inprop=url&piprop=thumbnail&pithumbsize={RequestedThumbWidthPx}";
        var tier2b = await FetchAndMapAsync("Wikipedia", autoUrl,
            root => MapWikipediaPagesResponse(root, title =>
                ContainsIgnoreCase(title, model.Model) &&
                !ContainsAnyTerm(title, ExcludedArticleTerms)), cancellationToken);
        if (tier2b.Status == CarImageStatus.RateLimited) return CacheAndReturn(cacheKey, tier2b);
        if (tier2b.Status == CarImageStatus.Found) return CacheAndReturn(cacheKey, tier2b);
        if (tier2b.Status == CarImageStatus.Unavailable) hadTransientError = true;

        if (hadTransientError) return new(CarImageStatus.Unavailable);
        return CacheAndReturn(cacheKey, new(CarImageStatus.NoImage));
    }

    private CarImageResult CacheAndReturn(string cacheKey, CarImageResult result)
    {
        var duration = result.Status switch
        {
            CarImageStatus.Found => TimeSpan.FromHours(12),
            CarImageStatus.NoImage => TimeSpan.FromMinutes(30),
            CarImageStatus.RateLimited => TimeSpan.FromMinutes(1),
            _ => (TimeSpan?)null
        };
        if (duration is not null) cache.Set(cacheKey, result, duration.Value);
        return result;
    }

    private async Task<CarImageResult> FetchAndMapAsync(
        string clientName,
        string relativeUrl,
        Func<JsonElement, CarImageResult> map,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await clientFactory.CreateClient(clientName).GetAsync(relativeUrl, cancellationToken);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                logger.LogWarning("{Client} search returned HTTP 429.", clientName);
                return new(CarImageStatus.RateLimited);
            }
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("{Client} search returned HTTP {StatusCode}.", clientName, (int)response.StatusCode);
                return new(CarImageStatus.Unavailable);
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            return map(document.RootElement);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("{Client} search timed out.", clientName);
            return new(CarImageStatus.Unavailable);
        }
        catch (HttpRequestException)
        {
            logger.LogWarning("{Client} search could not be completed.", clientName);
            return new(CarImageStatus.Unavailable);
        }
        catch (JsonException)
        {
            logger.LogWarning("{Client} returned an invalid search response.", clientName);
            return new(CarImageStatus.Unavailable);
        }
    }

    internal static CarImageResult MapCommonsSearchResponse(JsonElement root, int year, string make, string model)
    {
        var yearToken = year.ToString();
        foreach (var page in EnumeratePages(root))
        {
            var title = GetString(page, "title");
            if (string.IsNullOrWhiteSpace(title)) continue;
            if (!ContainsIgnoreCase(title, yearToken) ||
                !ContainsIgnoreCase(title, make) ||
                !ContainsIgnoreCase(title, model) ||
                ContainsAnyTerm(title, ExcludedImageTerms))
                continue;

            if (!page.TryGetProperty("imageinfo", out var infoArray) ||
                infoArray.ValueKind != JsonValueKind.Array ||
                infoArray.GetArrayLength() == 0)
                continue;

            var info = infoArray[0];
            if (info.ValueKind != JsonValueKind.Object) continue;

            var imageUrl = GetString(info, "thumburl") ?? GetString(info, "url");
            if (!IsValidWikimediaImageUrl(imageUrl)) continue;

            var width = GetInt(info, "thumbwidth") ?? GetInt(info, "width") ?? 0;
            var height = GetInt(info, "thumbheight") ?? GetInt(info, "height") ?? 0;
            if (width < MinImageWidthPx || (height > 0 && width < height)) continue;

            var descriptionUrl = NormalizeWikimediaPageUrl(GetString(info, "descriptionurl"), "commons.wikimedia.org", title);
            var artist = ExtractArtist(info);
            var cleanTitle = CleanFileTitle(title);
            var attribution = string.IsNullOrWhiteSpace(artist)
                ? $"Wikimedia Commons · {cleanTitle}"
                : $"Wikimedia Commons · {artist}";

            return new(
                CarImageStatus.Found,
                imageUrl,
                attribution,
                descriptionUrl,
                descriptionUrl,
                UnsplashUrl: null,
                IsExactVehicle: true);
        }

        return new(CarImageStatus.NoImage);
    }

    internal static CarImageResult MapWikipediaPagesResponse(JsonElement root, Func<string, bool> isTitleAllowed)
    {
        foreach (var page in EnumeratePages(root))
        {
            if (page.TryGetProperty("missing", out _)) continue;

            var title = GetString(page, "title");
            if (string.IsNullOrWhiteSpace(title) || !isTitleAllowed(title)) continue;

            if (!page.TryGetProperty("thumbnail", out var thumb) || thumb.ValueKind != JsonValueKind.Object)
                continue;

            var imageUrl = GetString(thumb, "source");
            var width = GetInt(thumb, "width") ?? 0;
            if (width < MinImageWidthPx || !IsValidWikimediaImageUrl(imageUrl)) continue;

            var articleUrl = NormalizeWikimediaPageUrl(GetString(page, "fullurl"), "en.wikipedia.org", title);
            return new(
                CarImageStatus.Found,
                imageUrl,
                $"Wikipedia · {title}",
                articleUrl,
                articleUrl,
                UnsplashUrl: null,
                IsExactVehicle: false);
        }

        return new(CarImageStatus.NoImage);
    }

    internal static bool IsValidWikimediaImageUrl(string? value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttps) return false;
        if (!uri.Host.Equals("upload.wikimedia.org", StringComparison.OrdinalIgnoreCase) &&
            !uri.Host.Equals("thumb.wikimedia.org", StringComparison.OrdinalIgnoreCase))
            return false;

        var decodedPath = Uri.UnescapeDataString(uri.AbsolutePath);
        if (decodedPath.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) ||
            decodedPath.EndsWith(".svg.png", StringComparison.OrdinalIgnoreCase) ||
            ContainsAnyTerm(decodedPath, ExcludedImageTerms))
            return false;

        return true;
    }

    private static IEnumerable<JsonElement> EnumeratePages(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("query", out var query) || query.ValueKind != JsonValueKind.Object ||
            !query.TryGetProperty("pages", out var pages) || pages.ValueKind != JsonValueKind.Object)
            return [];

        var list = new List<(int Index, JsonElement Page)>();
        var fallbackOrder = int.MaxValue / 2;
        foreach (var property in pages.EnumerateObject())
        {
            if (property.Value.ValueKind != JsonValueKind.Object) continue;
            var index = GetInt(property.Value, "index") ?? fallbackOrder++;
            list.Add((index, property.Value));
        }

        list.Sort((a, b) => a.Index.CompareTo(b.Index));
        return list.Select(x => x.Page);
    }

    private static string NormalizeWikimediaPageUrl(string? value, string defaultHost, string title)
    {
        if (Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
            uri.Scheme == Uri.UriSchemeHttps &&
            (uri.Host.Equals("en.wikipedia.org", StringComparison.OrdinalIgnoreCase) ||
             uri.Host.Equals("commons.wikimedia.org", StringComparison.OrdinalIgnoreCase)))
            return uri.ToString();

        var slug = Uri.EscapeDataString(title.Replace(' ', '_')).Replace("%3A", ":").Replace("%2F", "/");
        return $"https://{defaultHost}/wiki/{slug}";
    }

    private static string? ExtractArtist(JsonElement imageInfo)
    {
        if (!imageInfo.TryGetProperty("extmetadata", out var ext) || ext.ValueKind != JsonValueKind.Object ||
            !ext.TryGetProperty("Artist", out var artistObj) || artistObj.ValueKind != JsonValueKind.Object)
            return null;

        var raw = GetString(artistObj, "value");
        if (string.IsNullOrWhiteSpace(raw)) return null;

        var stripped = WebUtility.HtmlDecode(HtmlTagRegex().Replace(raw, " "));
        stripped = WhitespaceRegex().Replace(stripped, " ").Trim();
        return string.IsNullOrWhiteSpace(stripped) ? null : stripped;
    }

    private static string CleanFileTitle(string title)
    {
        var clean = title.StartsWith("File:", StringComparison.OrdinalIgnoreCase) ? title[5..] : title;
        var lastDot = clean.LastIndexOf('.');
        if (lastDot > 0) clean = clean[..lastDot];
        return clean.Replace('_', ' ').Trim();
    }

    private static string? GetString(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) &&
        value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static int? GetInt(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) &&
        value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number) ? number : null;

    private static bool ContainsIgnoreCase(string source, string value) =>
        source.Contains(value, StringComparison.OrdinalIgnoreCase);

    private static bool ContainsAnyTerm(string source, string[] terms) =>
        terms.Any(term => source.Contains(term, StringComparison.OrdinalIgnoreCase));

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
