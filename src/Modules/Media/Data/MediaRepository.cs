using Lms.Modules.Media.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Media.Data;

/// <summary>
/// EF Core implementation of <see cref="IMediaRepository"/>.
/// </summary>
public sealed class MediaRepository(MediaDbContext db) : IMediaRepository
{
    public Task<VideoAsset?> FindVideoByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Videos.Include(v => v.Renditions)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

    public Task<VideoAsset?> FindVideoByLessonIdAsync(Guid lessonId, CancellationToken cancellationToken = default) =>
        db.Videos.Include(v => v.Renditions)
            .FirstOrDefaultAsync(v => v.LessonId == lessonId, cancellationToken);

    public async Task<IReadOnlyList<VideoAsset>> GetVideosByStateAsync(
        VideoState state,
        CancellationToken cancellationToken = default) =>
        await db.Videos.Where(v => v.State == state)
            .ToListAsync(cancellationToken);

    public async Task AddVideoAsync(VideoAsset video, CancellationToken cancellationToken = default)
    {
        await db.Videos.AddAsync(video, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<LessonResource?> FindResourceByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Resources.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<LessonResource>> GetResourcesByLessonAsync(
        Guid lessonId,
        CancellationToken cancellationToken = default) =>
        await db.Resources.Where(r => r.LessonId == lessonId)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddResourceAsync(LessonResource resource, CancellationToken cancellationToken = default)
    {
        await db.Resources.AddAsync(resource, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<ImageAsset?> FindImageByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.Images.Include(i => i.Variants)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task AddImageAsync(ImageAsset image, CancellationToken cancellationToken = default)
    {
        await db.Images.AddAsync(image, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
