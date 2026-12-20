using System.Net;
using Lms.Modules.Enrollment.Domain;
using Lms.Enrollment.Tests.Infrastructure;
using Xunit;

namespace Lms.Enrollment.Tests;

public sealed class CourseAccessTests(EnrollmentApiFactory factory) : IClassFixture<EnrollmentApiFactory>
{
    [Fact]
    public async Task CanAccess_AllowsActiveFreeAndPurchaseEntitlements()
    {
        var freeUser = Guid.NewGuid();
        var purchaseUser = Guid.NewGuid();
        var freeCourse = Guid.NewGuid();
        var paidCourse = Guid.NewGuid();
        factory.SeedCourse(freeCourse, Guid.NewGuid());
        factory.SeedCourse(paidCourse, Guid.NewGuid(), price: 49m);
        await factory.SeedEnrollmentAsync(freeUser, freeCourse);
        await factory.SeedEnrollmentAsync(purchaseUser, paidCourse, EnrollmentSource.Purchase, Guid.NewGuid().ToString());

        Assert.True(await factory.CanAccessAsync(freeUser, freeCourse));
        Assert.True(await factory.CanAccessAsync(purchaseUser, paidCourse));
    }

    [Fact]
    public async Task CanAccess_AllowsOwnerAndAdminWithoutEnrollment()
    {
        var instructorId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, instructorId);
        factory.Roles.SetAdmin(adminId, true);

        Assert.True(await factory.CanAccessAsync(instructorId, courseId));
        Assert.True(await factory.CanAccessAsync(adminId, courseId));
    }

    [Fact]
    public async Task CanAccess_AllowsIncludedCourseWithActiveSubscription_AndDeniesWhenLapsed()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), includedInSubscription: true);
        factory.Subscriptions.SetActive(userId, true);

        Assert.True(await factory.CanAccessAsync(userId, courseId));

        factory.Subscriptions.SetActive(userId, false);
        await factory.InvalidateAccessAsync(userId, courseId);

        Assert.False(await factory.CanAccessAsync(userId, courseId));
    }

    [Fact]
    public async Task CanAccess_DeniesUnenrolledAndRevokedWith403AtEndpoint()
    {
        var unenrolledUser = Guid.NewGuid();
        var revokedUser = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid());
        var enrollment = await factory.SeedEnrollmentAsync(revokedUser, courseId);
        await factory.PublishPaymentRefundedAsync(Guid.NewGuid(), revokedUser, courseId, enrollment.Id);

        Assert.False(await factory.CanAccessAsync(unenrolledUser, courseId));
        Assert.False(await factory.CanAccessAsync(revokedUser, courseId));
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync(unenrolledUser, courseId)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync(revokedUser, courseId)).StatusCode);
    }

    [Fact]
    public async Task AccessCache_IsShortLivedAndInvalidatedOnEnrollment()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid());

        Assert.False(await factory.CanAccessAsync(userId, courseId));

        await factory.SeedEnrollmentAsync(userId, courseId);
        Assert.False(await factory.CanAccessAsync(userId, courseId), "cached denial should persist until invalidation");

        await factory.InvalidateAccessAsync(userId, courseId);
        Assert.True(await factory.CanAccessAsync(userId, courseId));

        factory.Clock.UtcNow = factory.Clock.UtcNow.AddSeconds(factory.Options.AccessCacheTtlSeconds + 1);
        await factory.SeedEnrollmentAsync(Guid.NewGuid(), Guid.NewGuid());
        Assert.True(await factory.CanAccessAsync(userId, courseId));
    }

    private async Task<HttpResponseMessage> GetAsync(Guid userId, Guid courseId)
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return await client.GetAsync($"/api/enrollments/courses/{courseId}/access");
    }
}
