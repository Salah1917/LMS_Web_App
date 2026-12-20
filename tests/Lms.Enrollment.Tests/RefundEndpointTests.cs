using System.Net;
using System.Net.Http.Json;
using Lms.Modules.Enrollment.Contracts;
using Lms.Modules.Enrollment.Domain;
using Lms.Enrollment.Tests.Infrastructure;
using Xunit;

namespace Lms.Enrollment.Tests;

public sealed class RefundEndpointTests(EnrollmentApiFactory factory) : IClassFixture<EnrollmentApiFactory>
{
    [Fact]
    public async Task Refund_PurchasedCourseWithinPolicy_CallsProviderPublishesEventAndRevokes()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49.99m);
        var enrollment = await factory.SeedEnrollmentAsync(
            userId, courseId, EnrollmentSource.Purchase, Guid.NewGuid().ToString());
        factory.SetProgress(userId, courseId, 5m);
        var callsBefore = factory.Refunder.CallCount;
        var revokedBefore = factory.Events.Revoked.Count;

        var response = await PostAsync(enrollment.Id, userId, "Changed my mind");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<RefundRequestResponse>();
        Assert.NotNull(body);
        Assert.Equal(enrollment.Id, body.EnrollmentId);
        Assert.Equal("completed", body.Status);
        Assert.Equal("Changed my mind", body.Reason);
        Assert.Equal(callsBefore + 1, factory.Refunder.CallCount);
        Assert.Equal(revokedBefore + 1, factory.Events.Revoked.Count);
        var updated = await factory.GetEnrollmentAsync(userId, courseId);
        Assert.NotNull(updated);
        Assert.Equal(EnrollmentStatus.Revoked, updated.Status);
    }

    [Fact]
    public async Task Refund_FreeAndSubscriptionEnrollments_Return422()
    {
        var freeUser = Guid.NewGuid();
        var subscriptionUser = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49m, includedInSubscription: true);
        var free = await factory.SeedEnrollmentAsync(freeUser, courseId);
        var subscription = await factory.SeedEnrollmentAsync(subscriptionUser, courseId, EnrollmentSource.Subscription);

        var freeResponse = await PostAsync(free.Id, freeUser);
        var subscriptionResponse = await PostAsync(subscription.Id, subscriptionUser);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, freeResponse.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, subscriptionResponse.StatusCode);
    }

    [Fact]
    public async Task Refund_ProgressAtOrAboveThreshold_Returns422()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49m);
        var enrollment = await factory.SeedEnrollmentAsync(
            userId, courseId, EnrollmentSource.Purchase, Guid.NewGuid().ToString());
        factory.SetProgress(userId, courseId, factory.Options.MaxProgressPercent);

        var response = await PostAsync(enrollment.Id, userId);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        Assert.NotNull(problem);
        Assert.Equal("refund_progress_too_high", problem.Code);
    }

    [Fact]
    public async Task Refund_WindowExpired_Returns422()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49m);
        var enrollment = await factory.SeedEnrollmentAsync(
            userId, courseId, EnrollmentSource.Purchase, Guid.NewGuid().ToString());
        factory.Clock.UtcNow = factory.Clock.UtcNow.AddDays(factory.Options.RefundWindowDays + 1);

        var response = await PostAsync(enrollment.Id, userId);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        Assert.NotNull(problem);
        Assert.Equal("refund_window_expired", problem.Code);
    }

    [Fact]
    public async Task Refund_AnotherUsersEnrollment_Returns404()
    {
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49m);
        var enrollment = await factory.SeedEnrollmentAsync(
            ownerId, courseId, EnrollmentSource.Purchase, Guid.NewGuid().ToString());

        var response = await PostAsync(enrollment.Id, otherUserId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Refund_ProviderFailure_Returns500AndDoesNotRevoke()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49m);
        var enrollment = await factory.SeedEnrollmentAsync(
            userId, courseId, EnrollmentSource.Purchase, Guid.NewGuid().ToString());
        factory.Refunder.FailNextRefund = true;

        var response = await PostAsync(enrollment.Id, userId);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var updated = await factory.GetEnrollmentAsync(userId, courseId);
        Assert.NotNull(updated);
        Assert.Equal(EnrollmentStatus.Active, updated.Status);
    }

    private async Task<HttpResponseMessage> PostAsync(Guid enrollmentId, Guid userId, string? reason = null)
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return await client.PostAsJsonAsync(
            $"/api/enrollments/{enrollmentId}/refund", new RefundRequestRequest(reason));
    }

    private sealed class ProblemResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("code")]
        public string? Code { get; set; }
    }
}
