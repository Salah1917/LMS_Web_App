namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Type of a lesson, determining its rendering and content handling.
/// </summary>
public enum LessonType
{
    /// <summary>Video lesson (HLS streaming via Media module).</summary>
    Video,

    /// <summary>Text/article lesson (Markdown/HTML content).</summary>
    Article,

    /// <summary>Quiz lesson (references a quiz from the Quizzes module).</summary>
    Quiz,

    /// <summary>Downloadable resource (PDF, ZIP, etc. via Media module).</summary>
    Resource
}