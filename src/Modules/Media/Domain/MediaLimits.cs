namespace Lms.Modules.Media.Domain;

/// <summary>
/// Validation and URL lifetime constants for the Media module.
/// </summary>
public static class MediaLimits
{
    public const long MaxVideoSizeBytes = 2L * 1024 * 1024 * 1024; // 2 GB
    public const long MaxResourceSizeBytes = 50L * 1024 * 1024; // 50 MB
    public const long MaxImageSizeBytes = 10L * 1024 * 1024; // 10 MB
    public const int MaxTranscodingAttempts = 3;

    public static readonly TimeSpan UploadUrlTtl = TimeSpan.FromHours(1);
    public static readonly TimeSpan StreamUrlTtl = TimeSpan.FromHours(4);
    public static readonly TimeSpan ResourceUrlTtl = TimeSpan.FromMinutes(15);

    public static readonly string[] AllowedVideoExtensions = [".mp4", ".mov", ".webm"];
    public static readonly string[] AllowedVideoContentTypes = ["video/mp4", "video/quicktime", "video/webm"];
    public static readonly string[] AllowedResourceExtensions = [".pdf", ".zip", ".docx"];
    public static readonly string[] AllowedResourceContentTypes =
    [
        "application/pdf",
        "application/zip",
        "application/x-zip-compressed",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
    ];
    public static readonly string[] AllowedImageContentTypes = ["image/jpeg", "image/png", "image/webp"];
}
