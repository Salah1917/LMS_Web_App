using System.Net;
using System.Net.Http.Json;
using Lms.Modules.Enrollment.Contracts;
using Lms.Modules.Enrollment.Domain;
using Lms.Enrollment.Tests.Infrastructure;
using Xunit;

namespace Lms.Enrollment.Tests;

public sealed class EnrollmentEndpointTests(EnrollmentApiFactory factory) : IClassFixture<EnrollmentApiFactory>
{
    [Fact]
    public async Task Enroll_PublishedFreeCourse_Returns201AndPublishesCourseEnrolled()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid());
        var enrolledBefore = factory.Events.Enrolled.Count;

        var response = await PostAsync($"/api/courses/{courseId}/enroll", userId);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<EnrollCourseResponse>();
        Assert.NotNull(body);
        Assert.Equal(userId, body.UserId);
        Assert.Equal(courseId, body.CourseId);
        Assert.Equal("free", body.Source);
        Assert.True(body.CountsForStatistics);
        Assert.Equal(enrolledBefore + 1, factory.Events.Enrolled.Count);
        Assert.Contains(factory.Events.Enrolled, e => e.CourseId == courseId && e.UserId == userId);
    }

    [Fact]
    public async Task Enroll_InstructorSelfEnrollment_IsAllowedButExcludedFromStatistics()
    {
        var instructorId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, instructorId);

        var response = await PostAsync($"/api/courses/{courseId}/enroll", instructorId);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<EnrollCourseResponse>();
        Assert.NotNull(body);
        Assert.True(body.IsInstructorSelfEnrollment);
        Assert.False(body.CountsForStatistics);
    }

    [Fact]
    public async Task Enroll_UnpublishedOrMissingCourse_Returns404()
    {
        var missingCourseId = Guid.NewGuid();
        var unpublishedCourseId = Guid.NewGuid();
        factory.SeedCourse(unpublishedCourseId, Guid.NewGuid(), published: false);

        var missing = await PostAsync($"/api/courses/{missingCourseId}/enroll", Guid.NewGuid());
        var unpublished = await PostAsync($"/api/courses/{unpublishedCourseId}/enroll", Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unpublished.StatusCode);
    }

    [Fact]
    public async Task Enroll_DuplicateUserAndCourse_Returns409WithExistingId()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid());
        var first = await PostAsync($"/api/courses/{courseId}/enroll", userId);
        var firstBody = await first.Content.ReadFromJsonAsync<EnrollCourseResponse>();

        var duplicate = await PostAsync($"/api/courses/{courseId}/enroll", userId);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var problem = await duplicate.Content.ReadFromJsonAsync<ProblemResponse>();
        Assert.NotNull(problem);
        Assert.Equal("already_enrolled", problem.Code);
        Assert.Equal(firstBody!.Id.ToString(), problem.EnrollmentId?.ToString());
    }

    [Fact]
    public async Task Enroll_PaidCourse_Returns402WithCheckoutInfo()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49.99m);

        var response = await PostAsync($"/api/courses/{courseId}/enroll", userId);

        Assert.Equal(HttpStatusCode.PaymentRequired, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        Assert.NotNull(problem);
        Assert.Equal("payment_required", problem.Code);
        Assert.Equal(factory.Options.CheckoutUrl, problem.CheckoutUrl);
        Assert.Equal(courseId, problem.CourseId);
    }

    [Fact]
    public async Task PaymentSucceeded_CreatesPurchaseEnrollmentOnceAndPublishesCourseEnrolled()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var paymentId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49.99m);
        var enrolledBefore = factory.Events.Enrolled.Count;

        await factory.PublishPaymentSucceededAsync(paymentId, userId, courseId);
        await factory.PublishPaymentSucceededAsync(paymentId, userId, courseId);

        var enrollment = await factory.GetEnrollmentAsync(userId, courseId);
        Assert.NotNull(enrollment);
        Assert.Equal(EnrollmentSource.Purchase, enrollment.Source);
        Assert.Equal(paymentId.ToString(), enrollment.PaymentId);
        Assert.Equal(enrolledBefore + 1, factory.Events.Enrolled.Count);
    }

    [Fact]
    public async Task PaymentRefunded_RevokesEnrollmentAndPublishesEnrollmentRevoked()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var paymentId = Guid.NewGuid();
        var enrollment = await factory.SeedEnrollmentAsync(
            userId, courseId, EnrollmentSource.Purchase, paymentId.ToString());
        var revokedBefore = factory.Events.Revoked.Count;

        await factory.PublishPaymentRefundedAsync(paymentId, userId, courseId, enrollment.Id);

        var updated = await factory.GetEnrollmentAsync(userId, courseId);
        Assert.NotNull(updated);
        Assert.Equal(EnrollmentStatus.Revoked, updated.Status);
        Assert.False(updated.HasAccess);
        Assert.Equal(revokedBefore + 1, factory.Events.Revoked.Count);
    }

    private async Task<HttpResponseMessage> PostAsync(string url, Guid userId)
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return await client.PostAsync(url, content: null);
    }

    private sealed class ProblemResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("code")]
        public string? Code { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("enrollment_id")]
        public Guid? EnrollmentId { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("checkout_url")]
        public string? CheckoutUrl { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("course_id")]
        public Guid? CourseId { get; set; }
    }
}
