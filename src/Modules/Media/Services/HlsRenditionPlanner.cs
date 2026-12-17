using Lms.Modules.Media.Domain;

namespace Lms.Modules.Media.Services;

/// <summary>
/// Chooses HLS renditions, skipping any ladder rung above the source resolution.
/// Segments and playlists are always laid out under <c>videos/{lesson_id}/</c>.
/// </summary>
public static class HlsRenditionPlanner
{
    public static readonly IReadOnlyList<(string Label, int Width, int Height)> Ladder =
    [
        ("360p", 640, 360),
        ("720p", 1280, 720),
        ("1080p", 1920, 1080)
    ];

    public static IReadOnlyList<RenditionDescriptor> Plan(Guid lessonId, int sourceWidth, int sourceHeight)
    {
        if (sourceWidth <= 0 || sourceHeight <= 0)
        {
            return [];
        }

        return Ladder
            .Where(rung => rung.Width <= sourceWidth && rung.Height <= sourceHeight)
            .Select(rung => new RenditionDescriptor(
                rung.Label,
                rung.Width,
                rung.Height,
                $"videos/{lessonId}/{rung.Label}/playlist.m3u8"))
            .ToList();
    }

    public static string MasterPlaylistKey(Guid lessonId) => $"videos/{lessonId}/master.m3u8";

    public static string ThumbnailKey(Guid lessonId) => $"videos/{lessonId}/thumbnail.jpg";
}
