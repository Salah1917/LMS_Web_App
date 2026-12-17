using Lms.Modules.Media.Domain;

namespace Lms.Modules.Media.Data;

/// <summary>
/// Persistence seam for Media aggregates. Implemented by <see cref="MediaRepository"/>.
/// </summary>
public interface IMediaRepository
{
    Task<VideoAsset?> FindVideoByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<VideoAsset?> FindVideoByLessonIdAsync(Guid lessonId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VideoAsset>> GetVideosByStateAsync(VideoState state, CancellationToken cancellationToken = default);
    Task AddVideoAsync(VideoAsset video, CancellationToken cancellationToken = default);

    Task<LessonResource?> FindResourceByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LessonResource>> GetResourcesByLessonAsync(Guid lessonId, CancellationToken cancellationToken = default);
    Task AddResourceAsync(LessonResource resource, CancellationToken cancellationToken = default);

    Task<ImageAsset?> FindImageByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddImageAsync(ImageAsset image, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
