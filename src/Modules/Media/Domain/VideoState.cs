namespace Lms.Modules.Media.Domain;

/// <summary>
/// Lifecycle of a lesson video, from upload through HLS transcoding.
/// </summary>
public enum VideoState
{
    /// <summary>A video lesson exists but no upload URL has been issued yet.</summary>
    AwaitingUpload,

    /// <summary>Raw object is in storage; transcoding work has been queued.</summary>
    Processing,

    /// <summary>HLS renditions and the master playlist are available.</summary>
    Ready,

    /// <summary>Transcoding failed after the configured number of retries.</summary>
    Failed
}
