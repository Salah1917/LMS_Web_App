namespace Lms.Modules.Media.Services;

/// <summary>
/// Deterministic three-variant image processor used until the ImageSharp
/// adapter is wired in.
/// </summary>
public sealed class StubImageProcessor : IImageProcessor
{
    public IReadOnlyList<(string Label, int Width, int Height)> Variants { get; set; } =
    [
        ("small", 256, 256),
        ("medium", 512, 512),
        ("large", 1024, 1024)
    ];

    public Task<IReadOnlyList<ImageVariantBytes>> CreateVariantsAsync(
        byte[] source,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = Variants
            .Select(v => new ImageVariantBytes(v.Label, v.Width, v.Height, source.ToArray(), "image/jpeg"))
            .ToList();

        return Task.FromResult<IReadOnlyList<ImageVariantBytes>>(result);
    }
}
