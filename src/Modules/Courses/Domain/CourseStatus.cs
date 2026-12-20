namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Lifecycle status of a course.
/// </summary>
public enum CourseStatus
{
    /// <summary>Course is being authored; not visible to students.</summary>
    Draft,

    /// <summary>Course is live and purchasable/enrollable.</summary>
    Published,

    /// <summary>Course was published but withdrawn by instructor or admin.</summary>
    Unpublished
}