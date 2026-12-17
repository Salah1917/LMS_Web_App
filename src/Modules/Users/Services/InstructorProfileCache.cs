using Lms.Modules.Users.Contracts;
using Microsoft.Extensions.Caching.Memory;

namespace Lms.Modules.Users.Services;

/// <summary>
/// Short-lived cache for public instructor profiles (5 minutes). Invalidated
/// explicitly on profile edits, instructor approval and status changes.
/// </summary>
public sealed class InstructorProfileCache(IMemoryCache cache)
{
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);
    private static string Key(Guid userId) => $"users:instructor:{userId}";

    public PublicInstructorResponse? Get(Guid userId) => cache.Get<PublicInstructorResponse>(Key(userId));

    public bool TryGet(Guid userId, out PublicInstructorResponse response)
    {
        response = cache.Get<PublicInstructorResponse>(Key(userId)) ?? throw new InvalidOperationException();
        return response is not null;
    }

    public void Set(Guid userId, PublicInstructorResponse response) =>
        cache.Set(Key(userId), response, Ttl);

    public void Remove(Guid userId) => cache.Remove(Key(userId));
}