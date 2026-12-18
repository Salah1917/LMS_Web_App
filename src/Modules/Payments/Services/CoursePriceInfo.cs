namespace Lms.Modules.Payments.Services;

/// <summary>Course pricing and eligibility info needed for checkout.</summary>
public sealed record CoursePriceInfo(
    Guid CourseId,
    Guid InstructorId,
    string Title,
    decimal Price,
    string Currency,
    bool IsPublished,
    bool IncludedInSubscription);
