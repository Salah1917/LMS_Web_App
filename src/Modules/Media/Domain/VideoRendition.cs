using Lms.SharedKernel.Domain;

namespace Lms.Modules.Media.Domain;

/// <summary>
/// One HLS rendition of a video asset (360p, 720p or 1080p).
/// </summary>
public sealed class VideoRendition : Entity<Guid>
{
    // EF Core constructor
    private VideoRendition() : base() { }

    private VideoRendition(Guid id, Guid videoAssetId, string label, int width, int height, string playlistKey)
        : base(id)
    {
        VideoAssetId = videoAssetId;
        Label = label;
        Width = width;
        Height = height;
        PlaylistKey = playlistKey;
    }

    public Guid VideoAssetId { get; private set; }
    public string Label { get; private set; } = null!;
    public int Width { get; private set; }
    public int Height { get; private set; }
    public string PlaylistKey { get; private set; } = null!;

    public static VideoRendition Create(
        Guid videoAssetId,
        string label,
        int width,
        int height,
        string playlistKey) =>
        new(Guid.NewGuid(), videoAssetId, label, width, height, playlistKey);
}
