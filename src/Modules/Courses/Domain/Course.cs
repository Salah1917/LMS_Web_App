using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Aggregate root for a course. Enforces publishing rules and curriculum invariants.
/// </summary>
public sealed class Course : AggregateRoot<Guid>
{
    public const int MaxTitleLength = 200;
    public const int MaxSubtitleLength = 500;
    public const int MaxDescriptionLength = 10_000;
    public const int MaxTags = 20;
    public const int MaxTagLength = 50;
    public const int MinLessonsForPublish = 3;
    public const int MinSectionsForPublish = 1;

    private readonly List<Section> _sections = [];
    private readonly List<string> _tags = [];

    // EF Core constructor
    private Course() : base(Guid.Empty) { }

    private Course(
        Guid id,
        Guid instructorId,
        Guid categoryId,
        string title,
        string? subtitle,
        string description,
        Money price,
        string language,
        string level,
        Slug slug,
        IClock clock)
        : base(id)
    {
        InstructorId = instructorId;
        CategoryId = categoryId;
        Title = title;
        Subtitle = subtitle;
        Description = description;
        Price = price;
        Language = language;
        Level = level;
        Slug = slug;
        Status = CourseStatus.Draft;
        ThumbnailUrl = null;
        CreatedAt = clock.UtcNow;
        UpdatedAt = clock.UtcNow;
        PublishedAt = null;
        StudentCount = 0;
        AverageRating = 0m;
        RatingCount = 0;
        TotalDurationSeconds = 0;
        LearningOutcomes = [];
        Requirements = [];
    }

    public Guid InstructorId { get; private set; }
    public Guid CategoryId { get; private set; }
    public Category? Category { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Subtitle { get; private set; }
    public string Description { get; private set; } = null!;
    public Money Price { get; private set; } = null!;
    public string Language { get; private set; } = null!;
    public string Level { get; private set; } = null!;
    public Slug Slug { get; private set; } = null!;
    public CourseStatus Status { get; private set; }
    public string? ThumbnailUrl { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public int StudentCount { get; private set; }
    public decimal AverageRating { get; private set; }
    public int RatingCount { get; private set; }
    public int TotalDurationSeconds { get; private set; }
    public IReadOnlyList<string> LearningOutcomes { get; private set; } = null!;
    public IReadOnlyList<string> Requirements { get; private set; } = null!;
    public IReadOnlyList<string> Tags => _tags.AsReadOnly();
    public IReadOnlyList<Section> Sections => _sections.AsReadOnly();

    public static Result<Course> Create(
        Guid instructorId,
        Guid categoryId,
        string title,
        string? subtitle,
        string description,
        Money price,
        string language,
        string level,
        Slug slug,
        IClock clock,
        IEnumerable<string>? tags = null,
        IEnumerable<string>? learningOutcomes = null,
        IEnumerable<string>? requirements = null)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<Course>.Failure("title_required", "Title is required.");
        }
        if (title.Length > MaxTitleLength)
        {
            return Result<Course>.Failure("title_too_long", $"Title cannot exceed {MaxTitleLength} characters.");
        }
        if (subtitle?.Length > MaxSubtitleLength)
        {
            return Result<Course>.Failure("subtitle_too_long", $"Subtitle cannot exceed {MaxSubtitleLength} characters.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            return Result<Course>.Failure("description_required", "Description is required.");
        }
        if (description.Length > MaxDescriptionLength)
        {
            return Result<Course>.Failure("description_too_long", $"Description cannot exceed {MaxDescriptionLength} characters.");
        }
        if (string.IsNullOrWhiteSpace(language))
        {
            return Result<Course>.Failure("language_required", "Language is required.");
        }
        if (string.IsNullOrWhiteSpace(level))
        {
            return Result<Course>.Failure("level_required", "Level is required.");
        }

        var course = new Course(
            Guid.NewGuid(),
            instructorId,
            categoryId,
            title.Trim(),
            subtitle?.Trim(),
            description.Trim(),
            price,
            language.Trim(),
            level.Trim(),
            slug,
            clock);

        if (tags is not null)
        {
            foreach (var tag in tags.Where(t => !string.IsNullOrWhiteSpace(t)))
            {
                var normalized = tag.Trim().ToLowerInvariant();
                if (normalized.Length <= MaxTagLength)
                {
                    course._tags.Add(normalized);
                }
            }
        }

        if (learningOutcomes is not null)
        {
            course.LearningOutcomes = learningOutcomes
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(l => l.Trim())
                .ToList();
        }

        if (requirements is not null)
        {
            course.Requirements = requirements
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Select(r => r.Trim())
                .ToList();
        }

        return Result<Course>.Success(course);
    }

    public Result UpdateDetails(
        string title,
        string? subtitle,
        string description,
        Money price,
        string language,
        string level,
        Guid categoryId,
        string? thumbnailUrl,
        IEnumerable<string>? tags,
        IEnumerable<string>? learningOutcomes,
        IEnumerable<string>? requirements,
        IClock clock)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result.Failure("title_required", "Title is required.");
        }
        if (title.Length > MaxTitleLength)
        {
            return Result.Failure("title_too_long", $"Title cannot exceed {MaxTitleLength} characters.");
        }
        if (subtitle?.Length > MaxSubtitleLength)
        {
            return Result.Failure("subtitle_too_long", $"Subtitle cannot exceed {MaxSubtitleLength} characters.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            return Result.Failure("description_required", "Description is required.");
        }
        if (description.Length > MaxDescriptionLength)
        {
            return Result.Failure("description_too_long", $"Description cannot exceed {MaxDescriptionLength} characters.");
        }
        if (string.IsNullOrWhiteSpace(language))
        {
            return Result.Failure("language_required", "Language is required.");
        }
        if (string.IsNullOrWhiteSpace(level))
        {
            return Result.Failure("level_required", "Level is required.");
        }

        Title = title.Trim();
        Subtitle = subtitle?.Trim();
        Description = description.Trim();
        Price = price;
        Language = language.Trim();
        Level = level.Trim();
        CategoryId = categoryId;
        ThumbnailUrl = string.IsNullOrWhiteSpace(thumbnailUrl) ? null : thumbnailUrl.Trim();
        UpdatedAt = clock.UtcNow;

        _tags.Clear();
        if (tags is not null)
        {
            foreach (var tag in tags.Where(t => !string.IsNullOrWhiteSpace(t)))
            {
                var normalized = tag.Trim().ToLowerInvariant();
                if (normalized.Length <= MaxTagLength)
                {
                    _tags.Add(normalized);
                }
            }
        }

        if (learningOutcomes is not null)
        {
            LearningOutcomes = learningOutcomes
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(l => l.Trim())
                .ToList();
        }

        if (requirements is not null)
        {
            Requirements = requirements
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Select(r => r.Trim())
                .ToList();
        }

        return Result.Success();
    }

    public Result UpdateSlug(Slug newSlug)
    {
        if (Status == CourseStatus.Published)
        {
            return Result.Failure("slug_immutable_published", "Cannot change slug of a published course.");
        }
        Slug = newSlug;
        UpdatedAt = DateTimeOffset.UtcNow; // clock not passed for this simple update
        return Result.Success();
    }

    public Result<Section> AddSection(string title, IClock clock)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<Section>.Failure("section_title_required", "Section title is required.");
        }

        var sortOrder = _sections.Count == 0 ? 0 : _sections.Max(s => s.SortOrder) + 1;
        var section = new Section(Guid.NewGuid(), Id, title.Trim(), sortOrder, clock);
        _sections.Add(section);
        UpdatedAt = clock.UtcNow;
        return Result<Section>.Success(section);
    }

    public Result<Lesson> AddLesson(
        Guid sectionId,
        string title,
        LessonType type,
        int durationSeconds,
        bool isPreview,
        IClock clock)
    {
        var section = _sections.FirstOrDefault(s => s.Id == sectionId && !s.IsDeleted);
        if (section is null)
        {
            return Result<Lesson>.Failure("section_not_found", "Section not found.");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<Lesson>.Failure("lesson_title_required", "Lesson title is required.");
        }

        var sortOrder = section.Lessons.Count == 0 ? 0 : section.Lessons.Max(l => l.SortOrder) + 1;
        var lesson = new Lesson(Guid.NewGuid(), sectionId, title.Trim(), type, durationSeconds, isPreview, sortOrder, clock);
        section.AddLesson(lesson);
        UpdatedAt = clock.UtcNow;
        RecalculateDuration();
        return Result<Lesson>.Success(lesson);
    }

    public Result ReorderSections(IReadOnlyList<Guid> sectionIds)
    {
        if (sectionIds.Count != _sections.Count(s => !s.IsDeleted))
        {
            return Result.Failure("reorder_count_mismatch", "Reorder list must contain all non-deleted sections.");
        }

        var sectionSet = new HashSet<Guid>(sectionIds);
        if (_sections.Where(s => !s.IsDeleted).Any(s => !sectionSet.Contains(s.Id)))
        {
            return Result.Failure("reorder_foreign_ids", "Reorder list contains foreign or missing section IDs.");
        }

        for (int i = 0; i < sectionIds.Count; i++)
        {
            var section = _sections.First(s => s.Id == sectionIds[i]);
            section.UpdateSortOrder(i);
        }

        UpdatedAt = DateTimeOffset.UtcNow;
        return Result.Success();
    }

    public Result ReorderLessons(Guid sectionId, IReadOnlyList<Guid> lessonIds)
    {
        var section = _sections.FirstOrDefault(s => s.Id == sectionId);
        if (section is null)
        {
            return Result.Failure("section_not_found", "Section not found.");
        }

        var activeLessons = section.Lessons.Where(l => !l.IsDeleted).ToList();
        if (lessonIds.Count != activeLessons.Count)
        {
            return Result.Failure("reorder_count_mismatch", "Reorder list must contain all non-deleted lessons in the section.");
        }

        var lessonSet = new HashSet<Guid>(lessonIds);
        if (activeLessons.Any(l => !lessonSet.Contains(l.Id)))
        {
            return Result.Failure("reorder_foreign_ids", "Reorder list contains foreign or missing lesson IDs.");
        }

        for (int i = 0; i < lessonIds.Count; i++)
        {
            var lesson = section.Lessons.First(l => l.Id == lessonIds[i]);
            lesson.UpdateSortOrder(i);
        }

        UpdatedAt = DateTimeOffset.UtcNow;
        return Result.Success();
    }

    public Result SoftDeleteSection(Guid sectionId)
    {
        var section = _sections.FirstOrDefault(s => s.Id == sectionId);
        if (section is null)
        {
            return Result.Failure("section_not_found", "Section not found.");
        }

        section.SoftDelete();
        UpdatedAt = DateTimeOffset.UtcNow;
        RecalculateDuration();
        return Result.Success();
    }

    public Result SoftDeleteLesson(Guid lessonId)
    {
        var lesson = _sections.SelectMany(s => s.Lessons).FirstOrDefault(l => l.Id == lessonId);
        if (lesson is null)
        {
            return Result.Failure("lesson_not_found", "Lesson not found.");
        }

        lesson.SoftDelete();
        UpdatedAt = DateTimeOffset.UtcNow;
        RecalculateDuration();
        return Result.Success();
    }

    public Result ValidateForPublish()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(Title))
            errors.Add("Title is required.");
        if (string.IsNullOrWhiteSpace(Description))
            errors.Add("Description is required.");
        if (string.IsNullOrWhiteSpace(ThumbnailUrl))
            errors.Add("Thumbnail is required.");
        if (Price.Amount < 0)
            errors.Add("Price cannot be negative.");

        var activeSections = _sections.Where(s => !s.IsDeleted).ToList();
        if (activeSections.Count < MinSectionsForPublish)
            errors.Add($"At least {MinSectionsForPublish} section(s) required.");

        var activeLessons = activeSections.SelectMany(s => s.Lessons.Where(l => !l.IsDeleted)).ToList();
        if (activeLessons.Count < MinLessonsForPublish)
            errors.Add($"At least {MinLessonsForPublish} lesson(s) required.");

        var videoLessons = activeLessons.Where(l => l.Type == LessonType.Video).ToList();
        var pendingVideos = videoLessons.Where(l => l.VideoState != VideoState.Ready).ToList();
        if (pendingVideos.Count > 0)
        {
            errors.Add($"Video lessons not ready: {string.Join(", ", pendingVideos.Select(l => l.Title))}");
        }

        if (errors.Count > 0)
        {
            return Result.Failure("publish_validation_failed", string.Join("; ", errors));
        }

        return Result.Success();
    }

    public Result Publish(IClock clock)
    {
        var validation = ValidateForPublish();
        if (!validation.IsSuccess)
        {
            return validation;
        }

        if (Status == CourseStatus.Published)
        {
            return Result.Failure("already_published", "Course is already published.");
        }

        Status = CourseStatus.Published;
        PublishedAt = clock.UtcNow;
        UpdatedAt = clock.UtcNow;

        RaiseDomainEvent(new CoursePublished(Id, InstructorId, Title, Slug.Value, clock.UtcNow));
        return Result.Success();
    }

    public Result Unpublish(IClock clock, bool isAdmin = false)
    {
        if (Status != CourseStatus.Published)
        {
            return Result.Failure("not_published", "Only published courses can be unpublished.");
        }

        Status = CourseStatus.Unpublished;
        UpdatedAt = clock.UtcNow;

        RaiseDomainEvent(new CourseUnpublished(Id, InstructorId, clock.UtcNow));
        return Result.Success();
    }

    public void IncrementStudentCount() => StudentCount++;
    public void DecrementStudentCount() => StudentCount = Math.Max(0, StudentCount - 1);

    public void UpdateRating(Rating rating, int previousCount, decimal previousAverage)
    {
        RatingCount = previousCount + 1;
        AverageRating = (previousAverage * previousCount + rating.Value) / RatingCount;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateRatingOnEdit(Rating oldRating, Rating newRating)
    {
        AverageRating = (AverageRating * RatingCount - oldRating.Value + newRating.Value) / RatingCount;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateRatingOnDelete(Rating deletedRating)
    {
        RatingCount = Math.Max(0, RatingCount - 1);
        if (RatingCount > 0)
        {
            AverageRating = (AverageRating * (RatingCount + 1) - deletedRating.Value) / RatingCount;
        }
        else
        {
            AverageRating = 0m;
        }
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateVideoState(Guid lessonId, VideoState state, int? durationSeconds = null)
    {
        var lesson = _sections.SelectMany(s => s.Lessons).FirstOrDefault(l => l.Id == lessonId);
        if (lesson is not null)
        {
            lesson.UpdateVideoState(state, durationSeconds);
            RecalculateDuration();
            UpdatedAt = DateTimeOffset.UtcNow;
        }
    }

    private void RecalculateDuration()
    {
        TotalDurationSeconds = _sections
            .Where(s => !s.IsDeleted)
            .SelectMany(s => s.Lessons.Where(l => !l.IsDeleted))
            .Sum(l => l.DurationSeconds);
    }
}