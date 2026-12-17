using Lms.Modules.Media.Domain;
using Lms.Modules.Media.Services;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Time;
using Xunit;

namespace Lms.Media.Tests;

public sealed class MediaDomainTests
{
    private static readonly IClock Clock = new SystemClock();

    [Fact]
    public void VideoAsset_follows_upload_processing_ready_state_machine()
    {
        var lessonId = Guid.NewGuid();
        var instructorId = Guid.NewGuid();
        var created = VideoAsset.Create(lessonId, instructorId, "lesson.mp4", "video/mp4", 1024, Clock);
        Assert.True(created.IsSuccess);
        var video = created.Value;

        Assert.Equal(VideoState.AwaitingUpload, video.State);
        Assert.Equal(0, video.ProgressPercent);

        Assert.True(video.MarkUploaded(Clock).IsSuccess);
        Assert.Equal(VideoState.Processing, video.State);
        Assert.Equal(1, video.Attempts);

        video.UpdateProgress(50, Clock);
        Assert.Equal(50, video.ProgressPercent);

        var renditions = HlsRenditionPlanner.Plan(lessonId, 1280, 720);
        var ready = video.MarkReady(
            HlsRenditionPlanner.MasterPlaylistKey(lessonId),
            600,
            HlsRenditionPlanner.ThumbnailKey(lessonId),
            renditions,
            Clock);

        Assert.True(ready.IsSuccess);
        Assert.Equal(VideoState.Ready, video.State);
        Assert.Equal(100, video.ProgressPercent);
        Assert.Equal(600, video.DurationSeconds);
        Assert.Equal(2, video.Renditions.Count);
        Assert.Contains(video.DomainEvents, e => e is VideoProcessed);
    }

    [Fact]
    public void VideoAsset_rejects_duplicate_upload_and_ready_to_failed_transitions()
    {
        var created = VideoAsset.Create(Guid.NewGuid(), Guid.NewGuid(), "lesson.mp4", "video/mp4", 1024, Clock);
        var video = created.Value;

        Assert.True(video.MarkUploaded(Clock).IsSuccess);
        var duplicate = video.MarkUploaded(Clock);
        Assert.False(duplicate.IsSuccess);
        Assert.Equal(ErrorType.Conflict, duplicate.Error!.Type);

        var renditions = HlsRenditionPlanner.Plan(video.LessonId, 1920, 1080);
        Assert.True(video.MarkReady("videos/x/master.m3u8", 600, null, renditions, Clock).IsSuccess);
        Assert.False(video.MarkFailed("late failure", Clock).IsSuccess);
    }

    [Fact]
    public void HlsRenditionPlanner_caps_renditions_at_source_resolution()
    {
        var lessonId = Guid.NewGuid();

        var small = HlsRenditionPlanner.Plan(lessonId, 640, 360);
        var single = Assert.Single(small);
        Assert.Equal("360p", single.Label);
        Assert.StartsWith($"videos/{lessonId}/360p/", single.PlaylistKey);

        var medium = HlsRenditionPlanner.Plan(lessonId, 1280, 720);
        Assert.Equal(new[] { "360p", "720p" }, medium.Select(r => r.Label));

        var full = HlsRenditionPlanner.Plan(lessonId, 1920, 1080);
        Assert.Equal(new[] { "360p", "720p", "1080p" }, full.Select(r => r.Label));
    }

    [Fact]
    public void FileValidator_checks_magic_bytes_and_reports_payload_too_large()
    {
        var validator = new FileValidator();
        var pdf = "%PDF-1.7 sample"u8.ToArray();
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01 };

        Assert.True(validator.ValidateResource("notes.pdf", "application/pdf", pdf.Length, pdf).IsSuccess);
        Assert.False(validator.ValidateResource("notes.pdf", "application/pdf", pdf.Length, "nope"u8.ToArray()).IsSuccess);
        Assert.True(validator.ValidateImage("image/png", png.Length, png).IsSuccess);

        var tooLarge = validator.ValidateVideo("movie.mp4", "video/mp4", MediaLimits.MaxVideoSizeBytes + 1);
        Assert.False(tooLarge.IsSuccess);
        Assert.Equal(ErrorType.PayloadTooLarge, tooLarge.Error!.Type);
    }
}
