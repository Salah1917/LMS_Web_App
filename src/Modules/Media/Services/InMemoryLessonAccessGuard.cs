using System.Collections.Concurrent;

namespace Lms.Modules.Media.Services;

/// <summary>
/// Configurable access guard used until the real Courses/Enrollment checks are
/// available behind <see cref="ILessonAccessGuard"/>. Instructors are allowed by
/// default; students are denied unless a test explicitly grants access.
/// </summary>
public sealed class InMemoryLessonAccessGuard : ILessonAccessGuard
{
    private readonly ConcurrentDictionary<Guid, Guid> _owners = new();
    private readonly ConcurrentDictionary<(Guid LessonId, Guid StudentId), bool> _studentAccess = new();
    private readonly ConcurrentDictionary<Guid, bool> _previews = new();

    public bool AllowAllInstructors { get; set; } = true;

    public void SetOwner(Guid lessonId, Guid instructorId) => _owners[lessonId] = instructorId;

    public void GrantStudentAccess(Guid lessonId, Guid studentId) =>
        _studentAccess[(lessonId, studentId)] = true;

    public void SetPreview(Guid lessonId, bool isPreview) => _previews[lessonId] = isPreview;

    public Task<bool> IsLessonInstructorAsync(
        Guid lessonId,
        Guid instructorId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(
            AllowAllInstructors ||
            (_owners.TryGetValue(lessonId, out var owner) && owner == instructorId));

    public Task<bool> CanStudentAccessAsync(
        Guid lessonId,
        Guid studentId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_studentAccess.ContainsKey((lessonId, studentId)));

    public Task<bool> IsPreviewLessonAsync(
        Guid lessonId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_previews.TryGetValue(lessonId, out var isPreview) && isPreview);
}
