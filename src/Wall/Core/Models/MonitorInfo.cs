namespace Wall.Core.Models;

public sealed class MonitorInfo
{
    public required string Id { get; init; }
    public required string DeviceName { get; init; }
    public required string DisplayName { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public bool IsPrimary { get; init; }
    public double DpiScale { get; init; } = 1.0;

    public string ResolutionText => $"{Width}×{Height}";
    public double AspectRatio => Height == 0 ? 16d / 9d : (double)Width / Height;
}
