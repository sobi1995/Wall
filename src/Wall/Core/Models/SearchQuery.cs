namespace Wall.Core.Models;

public sealed class SearchQuery
{
    public string? Text { get; set; }
    public IReadOnlyList<string> CategoryIds { get; set; } = [];
    public int MinWidth { get; set; } = 1920;
    public int MinHeight { get; set; } = 1080;
    public string? AspectRatio { get; set; }
    public int Page { get; set; } = 1;
    public bool Random { get; set; }
    public bool DualMonitor { get; set; }
    public bool Anime { get; set; }
}
