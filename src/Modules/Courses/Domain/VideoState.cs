namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Processing state of a video lesson.
/// </summary>
public enum VideoState
{
    /// <summary>Lesson expects a video but none uploaded yet.</summary>
    AwaitingUpload,

    /// <summary>Raw file uploaded; transcoding job queued or running.</summary>
    Processing,

    /// <summary>Transcoding succeeded; HLS renditions ready.</summary>
    Ready,

    /// <summary>Transcoding failed; check job logs.</summary>
    Failed
}