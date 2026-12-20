namespace Lms.Modules.Progress.Services;

/// <summary>Configuration for the progress flush and completion behavior.</summary>
public sealed class ProgressOptions
{
    public const string SectionName = "Progress";

    /// <summary>Interval between periodic position flushes.</summary>
    public TimeSpan FlushInterval { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// When true, position updates persist immediately instead of waiting for the
    /// periodic flush. Tests and low-volume deployments enable this.
    /// </summary>
    public bool FlushPositionsImmediately { get; set; }
}