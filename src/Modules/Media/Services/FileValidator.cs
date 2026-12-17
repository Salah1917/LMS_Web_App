using Lms.Modules.Media.Domain;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Media.Services;

/// <summary>
/// Extension/content-type/size validation with magic-byte checks for resources
/// and images. Kept as a seam so validation can be tightened without touching
/// endpoints or the domain.
/// </summary>
public sealed class FileValidator : IFileValidator
{
    public Result ValidateVideo(string fileName, string contentType, long sizeBytes)
    {
        if (!HasAllowedExtension(fileName, MediaLimits.AllowedVideoExtensions))
        {
            return Fail("video_type_not_allowed", "Only MP4, MOV and WebM video files are accepted.", ErrorType.Validation);
        }
        if (!MediaLimits.AllowedVideoContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
        {
            return Fail("video_content_type_not_allowed", "The video content type is not accepted.", ErrorType.Validation);
        }
        if (sizeBytes <= 0 || sizeBytes > MediaLimits.MaxVideoSizeBytes)
        {
            return Fail("video_size_invalid", "The video file is larger than the 2 GB limit.", ErrorType.PayloadTooLarge);
        }

        return Result.Success();
    }

    public Result ValidateResource(string fileName, string contentType, long sizeBytes, byte[] content)
    {
        if (!HasAllowedExtension(fileName, MediaLimits.AllowedResourceExtensions))
        {
            return Fail("resource_type_not_allowed", "Only PDF, ZIP and DOCX resources are accepted.", ErrorType.Validation);
        }
        if (!MediaLimits.AllowedResourceContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
        {
            return Fail("resource_content_type_not_allowed", "The resource content type is not accepted.", ErrorType.Validation);
        }
        if (sizeBytes <= 0 || sizeBytes > MediaLimits.MaxResourceSizeBytes)
        {
            return Fail("resource_size_invalid", "The resource file is larger than the 50 MB limit.", ErrorType.PayloadTooLarge);
        }
        if (content.Length != sizeBytes)
        {
            return Fail("resource_size_mismatch", "The declared size does not match the uploaded content.", ErrorType.Validation);
        }
        if (!IsPdf(content) && !IsZip(content))
        {
            return Fail("resource_magic_bytes_invalid", "The file content does not match an allowed resource type.", ErrorType.Validation);
        }

        return Result.Success();
    }

    public Result ValidateImage(string contentType, long sizeBytes, byte[] content)
    {
        if (!MediaLimits.AllowedImageContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
        {
            return Fail("image_content_type_not_allowed", "Only JPEG, PNG and WebP images are accepted.", ErrorType.Validation);
        }
        if (sizeBytes <= 0 || sizeBytes > MediaLimits.MaxImageSizeBytes)
        {
            return Fail("image_size_invalid", "The image file is larger than the 10 MB limit.", ErrorType.PayloadTooLarge);
        }
        if (content.Length != sizeBytes)
        {
            return Fail("image_size_mismatch", "The declared size does not match the uploaded content.", ErrorType.Validation);
        }
        if (!IsJpeg(content) && !IsPng(content) && !IsWebP(content))
        {
            return Fail("image_magic_bytes_invalid", "The file content does not match an allowed image type.", ErrorType.Validation);
        }

        return Result.Success();
    }

    private static bool HasAllowedExtension(string fileName, string[] allowed)
    {
        var extension = Path.GetExtension(fileName);
        return allowed.Contains(extension, StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsPdf(byte[] bytes) =>
        bytes.Length >= 4 && bytes[0] == (byte)'%' && bytes[1] == (byte)'P' &&
        bytes[2] == (byte)'D' && bytes[3] == (byte)'F';

    private static bool IsZip(byte[] bytes) =>
        bytes.Length >= 4 && bytes[0] == (byte)'P' && bytes[1] == (byte)'K' &&
        (bytes[2] == 3 && bytes[3] == 4 || bytes[2] == 5 && bytes[3] == 6 ||
         bytes[2] == 7 && bytes[3] == 8);

    private static bool IsJpeg(byte[] bytes) =>
        bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;

    private static bool IsPng(byte[] bytes) =>
        bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == (byte)'P' && bytes[2] == (byte)'N' &&
        bytes[3] == (byte)'G' && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A;

    private static bool IsWebP(byte[] bytes) =>
        bytes.Length >= 12 &&
        bytes[0] == (byte)'R' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F' && bytes[3] == (byte)'F' &&
        bytes[8] == (byte)'W' && bytes[9] == (byte)'E' && bytes[10] == (byte)'B' && bytes[11] == (byte)'P';

    private static Result Fail(string code, string description, ErrorType type) =>
        Result.Failure(new Error(code, description, type));
}
