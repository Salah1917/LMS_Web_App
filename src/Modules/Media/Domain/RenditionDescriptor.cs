namespace Lms.Modules.Media.Domain;

/// <summary>
/// A single HLS rendition produced by the transcoding pipeline.
/// </summary>
public sealed record RenditionDescriptor(
    string Label,
    int Width,
    int Height,
    string PlaylistKey);
