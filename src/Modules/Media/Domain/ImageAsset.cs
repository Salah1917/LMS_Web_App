using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;

namespace Lms.Modules.Media.Domain;

/// <summary>
/// Aggregate root for an uploaded image and its generated variants.
/// </summary>
public sealed class ImageAsset : AggregateRoot<Guid>
{
    public const int MaxFileNameLength = 255;
    public const int MaxContentTypeLength = 100;
    public const int MaxKeyLength = 1000;

    private readonly List<ImageVariant> _variants = [];

    // EF Core constructor
    private ImageAsset() : base(Guid.Empty) { }

    private ImageAsset(
        Guid id,
        Guid ownerId,
        ImageKind kind,
        string originalFileName,
        string contentType,
        long sizeBytes,
        string originalObjectKey,
        DateTimeOffset createdAt)
        : base(id)
    {
        OwnerId = ownerId;
        Kind = kind;
        OriginalFileName = originalFileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        OriginalObjectKey = originalObjectKey;
        CreatedAt = createdAt;
    }

    public Guid OwnerId { get; private set; }
    public ImageKind Kind { get; private set; }
    public string OriginalFileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public string OriginalObjectKey { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyList<ImageVariant> Variants => _variants.AsReadOnly();

    public static Result<ImageAsset> Create(
        Guid ownerId,
        ImageKind kind,
        string originalFileName,
        string contentType,
        long sizeBytes,
        DateTimeOffset createdAt)
    {
        if (ownerId == Guid.Empty)
        {
            return Result<ImageAsset>.Failure("owner_id_required", "An owner ID is required.");
        }
        if (string.IsNullOrWhiteSpace(originalFileName) || originalFileName.Length > MaxFileNameLength)
        {
            return Result<ImageAsset>.Failure("file_name_invalid", "A valid file name is required.");
        }
        if (string.IsNullOrWhiteSpace(contentType) || contentType.Length > MaxContentTypeLength)
        {
            return Result<ImageAsset>.Failure("content_type_invalid", "A valid content type is required.");
        }
        if (sizeBytes <= 0 || sizeBytes > MediaLimits.MaxImageSizeBytes)
        {
            return Result<ImageAsset>.Failure("file_size_invalid", "The file size is outside the allowed range.");
        }

        var safeName = originalFileName.Trim().Replace(' ', '_');
        if (safeName.Length > MaxFileNameLength)
        {
            safeName = safeName[..MaxFileNameLength];
        }

        var image = new ImageAsset(
            Guid.NewGuid(),
            ownerId,
            kind,
            originalFileName.Trim(),
            contentType.Trim(),
            sizeBytes,
            $"images/{kind.ToString().ToLowerInvariant()}/{Guid.NewGuid():N}/{safeName}",
            createdAt);

        image.RaiseDomainEvent(new ImageUploaded(
            image.Id, ownerId, kind, 0, createdAt));

        return Result<ImageAsset>.Success(image);
    }

    public void SetVariants(IReadOnlyList<ImageVariant> variants)
    {
        _variants.Clear();
        foreach (var variant in variants)
        {
            _variants.Add(variant);
        }
    }
}
