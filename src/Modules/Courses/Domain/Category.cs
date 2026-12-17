using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Course category. Supports hierarchical tree structure.
/// </summary>
public sealed class Category : Entity<Guid>
{
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 1000;

    private readonly List<Category> _children = [];

    // EF Core constructor
    private Category() : base() { }

    private Category(
        Guid id,
        string name,
        string? description,
        Guid? parentId,
        int sortOrder,
        IClock clock)
        : base(id)
    {
        Name = name;
        Description = description;
        ParentId = parentId;
        SortOrder = sortOrder;
        CourseCount = 0;
        CreatedAt = clock.UtcNow;
        UpdatedAt = clock.UtcNow;
    }

    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public Guid? ParentId { get; private set; }
    public int SortOrder { get; private set; }
    public int CourseCount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyList<Category> Children => _children.AsReadOnly();

    public static Result<Category> Create(
        string name,
        string? description,
        Guid? parentId,
        int sortOrder,
        IClock clock)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result<Category>.Failure("name_required", "Category name is required.");
        }
        if (name.Length > MaxNameLength)
        {
            return Result<Category>.Failure("name_too_long", $"Category name cannot exceed {MaxNameLength} characters.");
        }
        if (description?.Length > MaxDescriptionLength)
        {
            return Result<Category>.Failure("description_too_long", $"Description cannot exceed {MaxDescriptionLength} characters.");
        }

        return Result<Category>.Success(new Category(
            Guid.NewGuid(),
            name.Trim(),
            description?.Trim(),
            parentId,
            sortOrder,
            clock));
    }

    public Result Update(string name, string? description, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure("name_required", "Category name is required.");
        }
        if (name.Length > MaxNameLength)
        {
            return Result.Failure("name_too_long", $"Category name cannot exceed {MaxNameLength} characters.");
        }
        if (description?.Length > MaxDescriptionLength)
        {
            return Result.Failure("description_too_long", $"Description cannot exceed {MaxDescriptionLength} characters.");
        }

        Name = name.Trim();
        Description = description?.Trim();
        SortOrder = sortOrder;
        UpdatedAt = DateTimeOffset.UtcNow;
        return Result.Success();
    }

    public void AddChild(Category child)
    {
        _children.Add(child);
    }

    public void IncrementCourseCount() => CourseCount++;
    public void DecrementCourseCount() => CourseCount = Math.Max(0, CourseCount - 1);

    public bool HasCourses() => CourseCount > 0;
    public bool HasChildren() => _children.Count > 0;
}