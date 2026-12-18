using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Certificates.Domain;

/// <summary>
/// A learner's certificate for a completed course. The verification code and
/// PDF reference are immutable after issue; display metadata is a snapshot.
/// </summary>
public sealed class Certificate : Entity<Guid>
{
    public const int CodeLength = 12;
    public const int MaxNameLength = 200;
    public const int MaxStorageKeyLength = 500;

    private Certificate() : base(Guid.Empty)
    {
    }

    private Certificate(
        Guid id,
        Guid userId,
        Guid courseId,
        string studentName,
        string courseTitle,
        string instructorName,
        decimal completionPercent,
        DateTimeOffset completedAt,
        DateTimeOffset issuedAt,
        string verificationCode,
        string pdfStorageKey,
        string pdfContentType,
        IClock clock)
        : base(id)
    {
        UserId = userId;
        CourseId = courseId;
        StudentName = studentName;
        CourseTitle = courseTitle;
        InstructorName = instructorName;
        CompletionPercent = completionPercent;
        CompletedAt = completedAt;
        IssuedAt = issuedAt;
        VerificationCode = verificationCode;
        PdfStorageKey = pdfStorageKey;
        PdfContentType = pdfContentType;
        CreatedAt = clock.UtcNow;
        UpdatedAt = clock.UtcNow;
    }

    public Guid UserId { get; private set; }
    public Guid CourseId { get; private set; }
    public string StudentName { get; private set; } = string.Empty;
    public string CourseTitle { get; private set; } = string.Empty;
    public string InstructorName { get; private set; } = string.Empty;
    public decimal CompletionPercent { get; private set; }
    public DateTimeOffset CompletedAt { get; private set; }
    public DateTimeOffset IssuedAt { get; private set; }
    public string VerificationCode { get; private set; } = string.Empty;
    public string PdfStorageKey { get; private set; } = string.Empty;
    public string PdfContentType { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<Certificate> Issue(
        Guid userId,
        Guid courseId,
        string studentName,
        string courseTitle,
        string instructorName,
        decimal completionPercent,
        DateTimeOffset completedAt,
        DateTimeOffset issuedAt,
        string verificationCode,
        string pdfStorageKey,
        string pdfContentType,
        IClock clock)
    {
        Result<Certificate> Fail(string code, string description) => Fail<Certificate>(code, description);

        if (userId == Guid.Empty)
        {
            return Fail("user_id_required", "A user id is required.");
        }
        if (courseId == Guid.Empty)
        {
            return Fail("course_id_required", "A course id is required.");
        }
        if (string.IsNullOrWhiteSpace(studentName))
        {
            return Fail("student_name_required", "Student name is required.");
        }
        if (studentName.Length > MaxNameLength)
        {
            return Fail("student_name_too_long", $"Student name cannot exceed {MaxNameLength} characters.");
        }
        if (string.IsNullOrWhiteSpace(courseTitle))
        {
            return Fail("course_title_required", "Course title is required.");
        }
        if (courseTitle.Length > MaxNameLength)
        {
            return Fail("course_title_too_long", $"Course title cannot exceed {MaxNameLength} characters.");
        }
        if (string.IsNullOrWhiteSpace(instructorName))
        {
            return Fail("instructor_name_required", "Instructor name is required.");
        }
        if (instructorName.Length > MaxNameLength)
        {
            return Fail("instructor_name_too_long", $"Instructor name cannot exceed {MaxNameLength} characters.");
        }
        if (completionPercent < 0m || completionPercent > 100m)
        {
            return Fail("completion_percent_invalid", "Completion percent must be between zero and 100.");
        }
        var normalizedCode = verificationCode.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(verificationCode) ||
            normalizedCode.Length != CodeLength ||
            !IsBase32(normalizedCode))
        {
            return Fail("verification_code_invalid", $"A verification code must be {CodeLength} base32 characters.");
        }
        if (string.IsNullOrWhiteSpace(pdfStorageKey))
        {
            return Fail("pdf_storage_key_required", "A PDF storage key is required.");
        }
        if (pdfStorageKey.Length > MaxStorageKeyLength)
        {
            return Fail("pdf_storage_key_too_long", $"PDF storage key cannot exceed {MaxStorageKeyLength} characters.");
        }
        if (!string.Equals(pdfContentType, "application/pdf", StringComparison.OrdinalIgnoreCase))
        {
            return Fail("pdf_content_type_invalid", "The PDF content type must be application/pdf.");
        }

        return Result<Certificate>.Success(new Certificate(
            Guid.NewGuid(),
            userId,
            courseId,
            studentName.Trim(),
            courseTitle.Trim(),
            instructorName.Trim(),
            completionPercent,
            completedAt,
            issuedAt,
            verificationCode.Trim().ToUpperInvariant(),
            pdfStorageKey.Trim(),
            pdfContentType,
            clock));
    }

    private static bool IsBase32(string value)
    {
        foreach (var character in value)
        {
            var index = Alphabet.IndexOf(character);
            if (index < 0)
            {
                return false;
            }
        }

        return true;
    }

    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    private static Result<T> Fail<T>(string code, string description) =>
        Result<T>.Failure(new Error(code, description, ErrorType.Validation));

    private static Result Fail(string code, string description) =>
        Result.Failure(new Error(code, description, ErrorType.Validation));
}