using Lms.Modules.Enrollment.Contracts;
using Lms.Modules.Enrollment.Data;
using Lms.Modules.Enrollment.Domain;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;
using MediatR;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using EnrollmentAggregate = Lms.Modules.Enrollment.Domain.Enrollment;

namespace Lms.Modules.Enrollment.Services;

/// <summary>
/// Application facade implementing <see cref="IEnrollmentApi"/> and the public
/// access guard. Cross-module facts are reached only through the seams in this
/// module, never through direct references to other modules.
/// </summary>
public sealed class EnrollmentManager(
    IEnrollmentRepository repository,
    ICourseCatalog courses,
    ISubscriptionAccess subscriptions,
    IUserRoleProvider roles,
    IProgressLookup progress,
    IPaymentRefunder refunder,
    IAccessCache cache,
    IPublisher publisher,
    IClock clock,
    IOptions<EnrollmentOptions> options,
    ILogger<EnrollmentManager> logger) : IEnrollmentApi
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    private readonly ILogger<EnrollmentManager> _logger = logger;

    // ==================== Enrollment ====================

    public async Task<Result<EnrollCourseResponse>> EnrollInCourseAsync(
        Guid courseId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var course = await courses.GetAsync(courseId, cancellationToken);
        if (course is null || !course.IsPublished)
        {
            return Fail<EnrollCourseResponse>("course_not_enrollable", "The course is not available for enrollment.", ErrorType.NotFound);
        }

        var existing = await repository.FindByUserAndCourseAsync(userId, courseId, cancellationToken);
        if (existing is not null)
        {
            _logger.LogWarning("Enrollment already exists for user {UserId} in course {CourseId}", userId, courseId);
            return Result<EnrollCourseResponse>.Failure(new Error(
                "already_enrolled",
                "You are already enrolled in this course.",
                ErrorType.Conflict,
                new Dictionary<string, object?>
                {
                    ["enrollment_id"] = existing.Id,
                    ["status"] = existing.Status.ToString()
                }));
        }

        if (course.Price > 0m)
        {
            return Result<EnrollCourseResponse>.Failure(new Error(
                "payment_required",
                "This course requires payment before enrollment.",
                ErrorType.PaymentRequired,
                new Dictionary<string, object?>
                {
                    ["checkout_url"] = options.Value.CheckoutUrl,
                    ["course_id"] = courseId
                }));
        }

        var created = EnrollmentAggregate.Create(
            userId,
            courseId,
            EnrollmentSource.Free,
            course.InstructorId == userId,
            null,
            clock);
        if (!created.IsSuccess)
        {
            return Fail<EnrollCourseResponse>(created.Error!);
        }

        var enrollment = created.Value;
        await repository.AddAsync(enrollment, cancellationToken);
        await PublishEventsAsync(enrollment, cancellationToken);
        await InvalidateAccess(userId, courseId, cancellationToken);

        _logger.LogInformation("User {UserId} enrolled in course {CourseId}", userId, courseId);

        return Result<EnrollCourseResponse>.Success(MapEnrollment(enrollment));
    }

    // ==================== My learning ====================

    public async Task<Result<PagedResult<MyEnrollmentResponse>>> GetMyEnrollmentsAsync(
        Guid userId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var filter = string.IsNullOrWhiteSpace(status) ? "all" : status.Trim().ToLowerInvariant();
        if (filter is not ("all" or "in_progress" or "completed"))
        {
            return Fail<PagedResult<MyEnrollmentResponse>>(
                "invalid_status_filter",
                "Status must be in_progress, completed or all.",
                ErrorType.Validation);
        }

        page = page < 1 ? 1 : page;
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        var enrollments = await repository.GetByUserAsync(userId, null, cancellationToken);
        var courseIds = enrollments.Select(e => e.CourseId).Distinct().ToList();

        // Two batched cross-module reads per request, never one call per course.
        var progressSnapshots = await progress.GetProgressAsync(userId, courseIds, cancellationToken);
        var courseInfo = await courses.GetManyAsync(courseIds, cancellationToken);
        var coursesById = courseInfo.ToDictionary(c => c.CourseId);

        var items = new List<(MyEnrollmentResponse Response, DateTimeOffset Activity)>();
        foreach (var enrollment in enrollments)
        {
            progressSnapshots.TryGetValue(enrollment.CourseId, out var snapshot);
            snapshot ??= new CourseProgressSnapshot(0m, null, DateTimeOffset.MinValue, null);

            var completedAt = enrollment.CompletedAt ?? snapshot.CompletedAt;
            var effectiveStatus = enrollment.Status == EnrollmentStatus.Revoked
                ? "revoked"
                : completedAt.HasValue ? "completed" : "in_progress";

            if (filter == "in_progress" && effectiveStatus != "in_progress")
            {
                continue;
            }
            if (filter == "completed" && effectiveStatus != "completed")
            {
                continue;
            }

            var activity = snapshot.LastActivityAt > enrollment.LastActivityAt
                ? snapshot.LastActivityAt
                : enrollment.LastActivityAt;

            coursesById.TryGetValue(enrollment.CourseId, out var course);
            var response = new MyEnrollmentResponse(
                enrollment.Id,
                enrollment.CourseId,
                course?.Title ?? "Unknown course",
                course?.Slug,
                course?.ThumbnailUrl,
                course?.InstructorId ?? Guid.Empty,
                course?.Price ?? 0m,
                course?.Currency ?? "USD",
                enrollment.Source.ToString().ToLowerInvariant(),
                effectiveStatus,
                enrollment.EnrolledAt,
                snapshot.Percent,
                snapshot.LastLessonId,
                activity,
                completedAt);

            items.Add((response, activity));
        }

        var ordered = items
            .OrderByDescending(item => item.Activity)
            .ThenBy(item => item.Response.Id)
            .Select(item => item.Response)
            .ToList();

        var totalCount = ordered.Count;
        var pagedItems = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<PagedResult<MyEnrollmentResponse>>.Success(
            new PagedResult<MyEnrollmentResponse>(pagedItems, page, pageSize, totalCount, totalPages));
    }

    // ==================== Access guard ====================

    public async Task<bool> CanAccess(Guid userId, Guid courseId, CancellationToken cancellationToken = default)
    {
        var cached = await cache.TryGetAsync(userId, courseId, cancellationToken);
        if (cached.HasValue)
        {
            return cached.Value;
        }

        var allowed = await ComputeAccessAsync(userId, courseId, cancellationToken);
        await cache.SetAsync(
            userId,
            courseId,
            allowed,
            TimeSpan.FromSeconds(options.Value.AccessCacheTtlSeconds),
            cancellationToken);
        return allowed;
    }

    public async Task InvalidateAccess(Guid userId, Guid courseId, CancellationToken cancellationToken = default) =>
        await cache.InvalidateAsync(userId, courseId, cancellationToken);

    // ==================== Refunds ====================

    public async Task<Result<RefundRequestResponse>> RequestRefundAsync(
        Guid enrollmentId,
        Guid userId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        var enrollment = await repository.FindByIdAsync(enrollmentId, cancellationToken);
        if (enrollment is null || enrollment.UserId != userId)
        {
            return Fail<RefundRequestResponse>("enrollment_not_found", "Enrollment not found.", ErrorType.NotFound);
        }

        var progressSnapshots = await progress.GetProgressAsync(
            userId,
            [enrollment.CourseId],
            cancellationToken);
        progressSnapshots.TryGetValue(enrollment.CourseId, out var snapshot);
        var percent = snapshot?.Percent ?? 0m;

        var policy = new RefundPolicy(options.Value.RefundWindowDays, options.Value.MaxProgressPercent);
        var validation = enrollment.ValidateRefund(policy, percent, clock);
        if (!validation.IsSuccess)
        {
            return Fail<RefundRequestResponse>(validation.Error!);
        }

        var course = await courses.GetAsync(enrollment.CourseId, cancellationToken);
        var amount = course?.Price ?? 0m;
        var currency = course?.Currency ?? "USD";

        var outcome = await refunder.RefundAsync(
            new RefundRequestInput(
                ParsePaymentId(enrollment.PaymentId),
                enrollment.Id,
                enrollment.UserId,
                enrollment.CourseId,
                amount,
                currency,
                reason),
            cancellationToken);

        if (!outcome.Success)
        {
            return Fail<RefundRequestResponse>(
                outcome.ErrorCode ?? "payment_refund_failed",
                outcome.ErrorMessage ?? "The payment provider rejected the refund.",
                ErrorType.Failure);
        }

        var request = RefundRequest.Create(
            enrollment.Id,
            enrollment.UserId,
            enrollment.CourseId,
            enrollment.PaymentId,
            reason,
            outcome.RefundId,
            RefundRequestStatus.Completed,
            clock);
        await repository.AddRefundRequestAsync(request, cancellationToken);

        await publisher.Publish(
            new Lms.SharedKernel.Events.PaymentRefunded(
                ParseGuid(outcome.RefundId),
                ParsePaymentId(enrollment.PaymentId),
                enrollment.Id,
                enrollment.UserId,
                enrollment.CourseId,
                amount,
                currency,
                clock.UtcNow),
            cancellationToken);

        return Result<RefundRequestResponse>.Success(MapRefund(request));
    }

    // ==================== Helpers ====================

    private async Task<bool> ComputeAccessAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken)
    {
        if (await roles.IsAdminAsync(userId, cancellationToken))
        {
            return true;
        }

        var course = await courses.GetAsync(courseId, cancellationToken);
        if (course is null)
        {
            return false;
        }
        if (course.InstructorId == userId)
        {
            return true;
        }

        var enrollment = await repository.FindByUserAndCourseAsync(userId, courseId, cancellationToken);
        if (enrollment is not null &&
            enrollment.HasAccess &&
            enrollment.Source is EnrollmentSource.Free or EnrollmentSource.Purchase)
        {
            return true;
        }

        return course.IncludedInSubscription &&
               await subscriptions.HasActiveSubscriptionAsync(userId, cancellationToken);
    }

    private async Task PublishEventsAsync(AggregateRoot<Guid> aggregate, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in aggregate.DomainEvents.ToList())
        {
            if (domainEvent is INotification notification)
            {
                await publisher.Publish(notification, cancellationToken);
            }
        }

        aggregate.ClearDomainEvents();
    }

    private static EnrollCourseResponse MapEnrollment(EnrollmentAggregate enrollment) => new(
        enrollment.Id,
        enrollment.CourseId,
        enrollment.UserId,
        enrollment.Source.ToString().ToLowerInvariant(),
        enrollment.Status.ToString().ToLowerInvariant(),
        enrollment.EnrolledAt,
        enrollment.IsInstructorSelfEnrollment,
        enrollment.CountsForStatistics);

    private static RefundRequestResponse MapRefund(RefundRequest request) => new(
        request.Id,
        request.EnrollmentId,
        request.Status.ToString().ToLowerInvariant(),
        request.Reason,
        request.RefundId,
        request.RequestedAt);

    private static Guid ParsePaymentId(string? paymentId) =>
        Guid.TryParse(paymentId, out var parsed) ? parsed : Guid.Empty;

    private static Guid ParseGuid(string? value) =>
        Guid.TryParse(value, out var parsed) ? parsed : Guid.NewGuid();

    private static Result<T> Fail<T>(Error error) => Result<T>.Failure(error);

    private static Result<T> Fail<T>(string code, string description, ErrorType type = ErrorType.Failure) =>
        Result<T>.Failure(new Error(code, description, type));
}
