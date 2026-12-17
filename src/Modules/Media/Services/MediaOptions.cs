namespace Lms.Modules.Media.Services;

/// <summary>Configuration for the Media module's background processing.</summary>
public sealed class MediaOptions
{
    public const string SectionName = "Media";

    /// <summary>
    /// When false, queued transcoding jobs are not picked up automatically.
    /// Integration tests disable this and drive the processor explicitly.
    /// </summary>
    public bool AutoProcessTranscoding { get; set; } = true;
}
