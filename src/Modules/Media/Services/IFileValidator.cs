using Lms.SharedKernel.Common;

namespace Lms.Modules.Media.Services;

/// <summary>
/// Validates file metadata and, where applicable, magic bytes before storage.
/// </summary>
public interface IFileValidator
{
    Result ValidateVideo(string fileName, string contentType, long sizeBytes);
    Result ValidateResource(string fileName, string contentType, long sizeBytes, byte[] content);
    Result ValidateImage(string contentType, long sizeBytes, byte[] content);
}
