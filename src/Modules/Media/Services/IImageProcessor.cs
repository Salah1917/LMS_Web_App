namespace Lms.Modules.Media.Services;

/// <summary>Bytes for one resized image variant.</summary>
public sealed record ImageVariantBytes(
    string Label,
    int Width,
    int Height,
    byte[] Content,
    string ContentType);

/// <summary>Seam over ImageSharp image resizing.</summary>
public interface IImageProcessor
{
    Task<IReadOnlyList<ImageVariantBytes>> CreateVariantsAsync(
        byte[] source,
        CancellationToken cancellationToken = default);
}
