using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Lesson within a section. Supports multiple content types.
/// </summary>
public sealed class Lesson : Entity<Guid>
{
    public const int MaxTitleLength = 200;
    public const int MaxContentLength = 50_000;

    // EF Core constructor
    private Lesson() : base() { }

    internal Lesson(
        Guid id,
        Guid sectionId,
        string title,
        LessonType type,
        int durationSeconds,
        bool isPreview,
        int sortOrder,
        IClock clock)
        : base(id)
    {
        SectionId = sectionId;
        Title = title;
        Type = type;
        DurationSeconds = durationSeconds;
        IsPreview = isPreview;
        SortOrder = sortOrder;
        Content = null;
        VideoUrl = null;
        VideoState = type == LessonType.Video ? VideoState.AwaitingUpload : VideoState.Ready;
        QuizId = null;
        ResourceUrl = null;
        CreatedAt = clock.UtcNow;
        UpdatedAt = clock.UtcNow;
        DeletedAt = null;
    }

    public Guid SectionId { get; private set; }
    public Section? Section { get; private set; }
    public string Title { get; private set; } = null!;
    public LessonType Type { get; private set; }
    public int DurationSeconds { get; private set; }
    public bool IsPreview { get; private set; }
    public int SortOrder { get; private set; }
    public string? Content { get; internal set; } // For article type: markdown/HTML
    public string? VideoUrl { get; internal set; } // HLS master playlist URL (Media module)
    public VideoState VideoState { get; internal set; }
    public Guid? QuizId { get; internal set; } // Reference to Quizzes module
    public string? ResourceUrl { get; internal set; } // For resource type: signed URL (Media module)
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;

    public static Result<Lesson> Create(
        Guid sectionId,
        string title,
        LessonType type,
        int durationSeconds,
        bool isPreview,
        int sortOrder,
        IClock clock,
        string? content = null,
        Guid? quizId = null)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<Lesson>.Failure("lesson_title_required", "Lesson title is required.");
        }
        if (title.Length > MaxTitleLength)
        {
            return Result<Lesson>.Failure("lesson_title_too_long", $"Lesson title cannot exceed {MaxTitleLength} characters.");
        }
        if (durationSeconds < 0)
        {
            return Result<Lesson>.Failure("duration_invalid", "Duration cannot be negative.");
        }
        if (type == LessonType.Article && string.IsNullOrWhiteSpace(content))
        {
            return Result<Lesson>.Failure("content_required", "Article lessons require content.");
        }
        if (type == LessonType.Quiz && quizId is null)
        {
            return Result<Lesson>.Failure("quiz_id_required", "Quiz lessons require a quiz ID.");
        }
        if (type == LessonType.Resource)
        {
            // Resource URL will be set after upload
        }

        var lesson = new Lesson(
            Guid.NewGuid(),
            sectionId,
            title.Trim(),
            type,
            durationSeconds,
            isPreview,
            sortOrder,
            clock);

        if (type == LessonType.Article)
        {
            lesson.Content = content?.Trim();
        }
        if (type == LessonType.Quiz)
        {
            lesson.QuizId = quizId;
        }

        return Result<Lesson>.Success(lesson);
    }

    public Result<Lesson> UpdateDetails(
        string title,
        LessonType type,
        int durationSeconds,
        bool isPreview,
        IClock clock,
        string? content = null,
        Guid? quizId = null)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<Lesson>.Failure("lesson_title_required", "Lesson title is required.");
        }
        if (title.Length > MaxTitleLength)
        {
            return Result<Lesson>.Failure("lesson_title_too_long", $"Lesson title cannot exceed {MaxTitleLength} characters.");
        }
        if (durationSeconds < 0)
        {
            return Result<Lesson>.Failure("duration_invalid", "Duration cannot be negative.");
        }

        Title = title.Trim();
        Type = type;
        DurationSeconds = durationSeconds;
        IsPreview = isPreview;
        UpdatedAt = clock.UtcNow;

        if (type == LessonType.Article)
        {
            Content = content?.Trim();
            VideoUrl = null;
            VideoState = VideoState.Ready;
            QuizId = null;
            ResourceUrl = null;
        }
        else if (type == LessonType.Quiz)
        {
            if (quizId is null)
            {
                return Result<Lesson>.Failure("quiz_id_required", "Quiz lessons require a quiz ID.");
            }
            QuizId = quizId;
            Content = null;
            VideoUrl = null;
            VideoState = VideoState.Ready;
            ResourceUrl = null;
        }
        else if (type == LessonType.Resource)
        {
            Content = null;
            VideoUrl = null;
            VideoState = VideoState.Ready;
            QuizId = null;
            // ResourceUrl kept as-is (set after upload)
        }
        else // Video
        {
            Content = null;
            QuizId = null;
            ResourceUrl = null;
            // VideoUrl and VideoState kept as-is
        }

        return Result<Lesson>.Success(this);
    }

    public void UpdateSortOrder(int sortOrder)
    {
        SortOrder = sortOrder;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SetVideoUrl(string videoUrl)
    {
        VideoUrl = videoUrl;
        VideoState = VideoState.Ready;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateVideoState(VideoState state, int? durationSeconds = null)
    {
        VideoState = state;
        if (durationSeconds.HasValue)
        {
            DurationSeconds = durationSeconds.Value;
        }
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SetResourceUrl(string resourceUrl)
    {
        ResourceUrl = resourceUrl;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SoftDelete()
    {
        if (!IsDeleted)
        {
            DeletedAt = DateTimeOffset.UtcNow;
            UpdatedAt = DateTimeOffset.UtcNow;
        }
    }
}