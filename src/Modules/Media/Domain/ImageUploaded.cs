using Lms.SharedKernel.Domain;
using MediatR;

namespace Lms.Modules.Media.Domain;

/// <summary>
/// Published when an image (thumbnail, avatar, ...) and its variants are stored.
/// </summary>
public sealed class ImageUploaded : DomainEvent, INotification
{
    public Guid ImageId { get; }
    public Guid OwnerId { get; }
    public ImageKind Kind { get; }
    public int VariantCount { get; }

    public ImageUploaded(
        Guid imageId,
        Guid ownerId,
        ImageKind kind,
        int variantCount,
        DateTimeOffset occurredAt)
        : base(occurredAt)
    {
        ImageId = imageId;
        OwnerId = ownerId;
        Kind = kind;
        VariantCount = variantCount;
    }
}
