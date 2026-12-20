using System.Text.Json.Serialization;

namespace Wall.Core.Models;

public sealed class WallpaperItem
{
    public string Id { get; set; } = "";
    public string ProviderId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Photographer { get; set; } = "";
    public string PhotographerUrl { get; set; } = "";
    public string SourceUrl { get; set; } = "";
    public string PreviewUrl { get; set; } = "";
    public string FullUrl { get; set; } = "";
    public int Width { get; set; }
    public int Height { get; set; }
    public string CategoryId { get; set; } = "";
    public string FileType { get; set; } = "image/jpeg";
    public long FileSize { get; set; }
    public string? LocalPath { get; set; }
    public DateTimeOffset? CachedAt { get; set; }

    [JsonIgnore]
    public string ResolutionText => Width > 0 && Height > 0 ? $"{Width}×{Height}" : "—";

    [JsonIgnore]
    public string SourceSite => ProviderId switch
    {
        "Wallhaven" => "wallhaven.cc",
        "Wikimedia" => "commons.wikimedia.org",
        "NASA" => "images.nasa.gov",
        "Picsum" => "picsum.photos",
        "Local" => "local",
        _ => string.IsNullOrWhiteSpace(ProviderId) ? "unknown" : ProviderId
    };

    [JsonIgnore]
    public string Attribution
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Photographer) && !string.IsNullOrWhiteSpace(SourceSite))
                return $"{Photographer} · {SourceSite}";
            if (!string.IsNullOrWhiteSpace(Photographer))
                return Photographer;
            return SourceSite;
        }
    }

    [JsonIgnore]
    public double AspectRatio => Height == 0 ? 0 : (double)Width / Height;

    public WallpaperItem Clone() => (WallpaperItem)MemberwiseClone();
}
