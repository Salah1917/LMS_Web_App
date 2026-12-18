using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Enrollment.Domain;

/// <summary>
/// Aggregate root for a learner's entitlement to a course. Enforces uniqueness
/// intent, lifecycle transitions and refund eligibility inside the module boundary.
/// </summary>
public sealed class Enrollment : AggregateRoot<Guid>
{
    public const int MaxPaymentIdLength = 100;
    public const int MaxReasonLength = 500;

    // EF Core constructor
    private Enrollment() : base(Guid.Empty) { }

    private Enrollment(
        Guid id,
        Guid userId,
        Guid courseId,
        EnrollmentSource source,
        bool isInstructorSelfEnrollment,
        string? paymentId,
        DateTimeOffset enrolledAt)
        : base(id)
    {
        UserId = userId;
        CourseId = courseId;
        Source = source;
        Status = EnrollmentStatus.Active;
        IsInstructorSelfEnrollment = isInstructorSelfEnrollment;
        PaymentId = paymentId;
        EnrolledAt = enrolledAt;
        LastActivityAt = enrolledAt;
        CompletedAt = null;
        RevokedAt = null;
        RevokeReason = null;
    }

    public Guid UserId { get; private set; }
    public Guid CourseId { get; private set; }
    public EnrollmentSource Source { get; private set; }
    public EnrollmentStatus Status { get; private set; }
    public bool IsInstructorSelfEnrollment { get; private set; }
    public string? PaymentId { get; private set; }
    public DateTimeOffset EnrolledAt { get; private set; }
    public DateTimeOffset LastActivityAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public string? RevokeReason { get; private set; }

    /// <summary>Instructor self-enrollments are excluded from stats and revenue.</summary>
    public bool CountsForStatistics => !IsInstructorSelfEnrollment;

    /// <summary>Active and completed enrollments both grant course access.</summary>
    public bool HasAccess => Status is EnrollmentStatus.Active or EnrollmentStatus.Completed;

    public static Result<Enrollment> Create(
        Guid userId,
        Guid courseId,
        EnrollmentSource source,
        bool isInstructorSelfEnrollment,
        string? paymentId,
        IClock clock)
    {
        if (userId == Guid.Empty)
        {
            return Fail<Enrollment>("user_id_required", "A user id is required.", ErrorType.Validation);
        }
        if (courseId == Guid.Empty)
        {
            return Fail<Enrollment>("course_id_required", "A course id is required.", ErrorType.Validation);
        }
        if (source == EnrollmentSource.Purchase && string.IsNullOrWhiteSpace(paymentId))
        {
            return Fail<Enrollment>("payment_id_required", "A payment id is required for purchases.", ErrorType.Validation);
        }
        if (paymentId?.Length > MaxPaymentIdLength)
        {
            return Fail<Enrollment>("payment_id_too_long", "The payment id is too long.", ErrorType.Validation);
        }

        var enrollment = new Enrollment(
            Guid.NewGuid(),
            userId,
            courseId,
            source,
            isInstructorSelfEnrollment,
            string.IsNullOrWhiteSpace(paymentId) ? null : paymentId.Trim(),
            clock.UtcNow);
        enrollment.RaiseDomainEvent(new CourseEnrolled(
            enrollment.Id,
            userId,
            courseId,
            source,
            isInstructorSelfEnrollment,
            clock.UtcNow));

        return Result<Enrollment>.Success(enrollment);
    }

    public Result Complete(IClock clock)
    {
        if (Status == EnrollmentStatus.Revoked)
        {
            return Fail("enrollment_revoked", "A revoked enrollment cannot be completed.", ErrorType.Conflict);
        }

        if (Status != EnrollmentStatus.Completed)
        {
            Status = EnrollmentStatus.Completed;
            CompletedAt = clock.UtcNow;
            LastActivityAt = clock.UtcNow;
        }

        return Result.Success();
    }

    public Result Revoke(string reason, IClock clock)
    {
        if (Status == EnrollmentStatus.Revoked)
        {
            return Result.Success();
        }

        Status = EnrollmentStatus.Revoked;
        RevokedAt = clock.UtcNow;
        LastActivityAt = clock.UtcNow;
        RevokeReason = string.IsNullOrWhiteSpace(reason) ? "access_revoked" : reason.Trim();
        if (RevokeReason.Length > MaxReasonLength)
        {
            RevokeReason = RevokeReason[..MaxReasonLength];
        }

        RaiseDomainEvent(new EnrollmentRevoked(Id, UserId, CourseId, RevokeReason, clock.UtcNow));
        return Result.Success();
    }

    public Result ValidateRefund(RefundPolicy policy, decimal progressPercent, IClock clock)
    {
        if (Source != EnrollmentSource.Purchase)
        {
            return Fail("refund_source_not_refundable", "Only purchased enrollments can be refunded.", ErrorType.Validation);
        }
        if (Status != EnrollmentStatus.Active)
        {
            return Fail("refund_enrollment_not_active", "The enrollment is no longer active.", ErrorType.Validation);
        }
        if (clock.UtcNow - EnrolledAt > TimeSpan.FromDays(policy.WindowDays))
        {
            return Fail("refund_window_expired", "The refund window has expired.", ErrorType.Validation);
        }
        if (progressPercent >= policy.MaxProgressPercent)
        {
            return Fail("refund_progress_too_high", "Course progress exceeds the refund threshold.", ErrorType.Validation);
        }

        return Result.Success();
    }

    public void Touch(DateTimeOffset activityAt)
    {
        if (activityAt > LastActivityAt)
        {
            LastActivityAt = activityAt;
        }
    }

    private static Result Fail(string code, string description, ErrorType type) =>
        Result.Failure(new Error(code, description, type));

    private static Result<T> Fail<T>(string code, string description, ErrorType type) =>
        Result<T>.Failure(new Error(code, description, type));
}
