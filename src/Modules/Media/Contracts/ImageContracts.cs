using System.Text.Json.Serialization;

namespace Lms.Modules.Media.Contracts;

/// <summary>Request to store an image and its variants.</summary>
public sealed class CreateImageRequest
{
    [JsonPropertyName("kind")]
    public string? Kind { get; set; }
}

/// <summary>A resized image variant.</summary>
public sealed record ImageVariantResponse(
    [property: JsonPropertyName("label")] string Label,
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("width")] int Width,
    [property: JsonPropertyName("height")] int Height);

/// <summary>Stored image with its generated variants.</summary>
public sealed record ImageResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("kind")] string Kind,
    [property: JsonPropertyName("original_url")] string OriginalUrl,
    [property: JsonPropertyName("variants")] IReadOnlyList<ImageVariantResponse> Variants,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt);
