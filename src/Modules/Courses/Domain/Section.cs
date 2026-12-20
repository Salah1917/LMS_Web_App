using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Section (chapter/module) within a course. Contains ordered lessons.
/// </summary>
public sealed class Section : Entity<Guid>
{
    public const int MaxTitleLength = 200;

    private readonly List<Lesson> _lessons = [];

    // EF Core constructor
    private Section() : base() { }

    internal Section(Guid id, Guid courseId, string title, int sortOrder, IClock clock)
        : base(id)
    {
        CourseId = courseId;
        Title = title;
        SortOrder = sortOrder;
        CreatedAt = clock.UtcNow;
        UpdatedAt = clock.UtcNow;
        DeletedAt = null;
    }

    public Guid CourseId { get; private set; }
    public Course? Course { get; private set; }
    public string Title { get; private set; } = null!;
    public int SortOrder { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;
    public IReadOnlyList<Lesson> Lessons => _lessons.AsReadOnly();

    public static Section Create(Guid courseId, string title, int sortOrder, IClock clock)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("Section title is required.");
        }
        if (title.Length > MaxTitleLength)
        {
            throw new DomainException($"Section title cannot exceed {MaxTitleLength} characters.");
        }

        return new Section(Guid.NewGuid(), courseId, title.Trim(), sortOrder, clock);
    }

    public Result UpdateTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result.Failure("section_title_required", "Section title is required.");
        }
        if (title.Length > MaxTitleLength)
        {
            return Result.Failure("section_title_too_long", $"Section title cannot exceed {MaxTitleLength} characters.");
        }

        Title = title.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
        return Result.Success();
    }

    public void UpdateSortOrder(int sortOrder)
    {
        SortOrder = sortOrder;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    internal void AddLesson(Lesson lesson)
    {
        _lessons.Add(lesson);
    }

    public Result<Lesson> UpdateLesson(
        Guid lessonId,
        string title,
        LessonType type,
        int durationSeconds,
        bool isPreview,
        IClock clock)
    {
        var lesson = _lessons.FirstOrDefault(l => l.Id == lessonId && !l.IsDeleted);
        if (lesson is null)
        {
            return Result<Lesson>.Failure("lesson_not_found", "Lesson not found.");
        }

        return lesson.UpdateDetails(title, type, durationSeconds, isPreview, clock);
    }

    public void SoftDelete()
    {
        if (!IsDeleted)
        {
            DeletedAt = DateTimeOffset.UtcNow;
            UpdatedAt = DateTimeOffset.UtcNow;
            foreach (var lesson in _lessons.Where(l => !l.IsDeleted))
            {
                lesson.SoftDelete();
            }
        }
    }
}