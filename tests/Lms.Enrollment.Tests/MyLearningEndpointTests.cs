using System.Net;
using System.Net.Http.Json;
using Lms.Modules.Enrollment.Contracts;
using Lms.Modules.Enrollment.Domain;
using Lms.SharedKernel.Common;
using Lms.Enrollment.Tests.Infrastructure;
using Xunit;

namespace Lms.Enrollment.Tests;

public sealed class MyLearningEndpointTests(EnrollmentApiFactory factory) : IClassFixture<EnrollmentApiFactory>
{
    [Fact]
    public async Task GetMyEnrollments_ReturnsOnlyCurrentUserSortedByActivityAndBatched()
    {
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var oldCourseId = Guid.NewGuid();
        var recentCourseId = Guid.NewGuid();
        factory.SeedCourse(oldCourseId, Guid.NewGuid(), title: "Old course");
        factory.SeedCourse(recentCourseId, Guid.NewGuid(), title: "Recent course");
        await factory.SeedEnrollmentAsync(userId, oldCourseId);
        await factory.SeedEnrollmentAsync(userId, recentCourseId);
        await factory.SeedEnrollmentAsync(otherUserId, oldCourseId);
        factory.SetProgress(userId, oldCourseId, 10m, factory.Clock.UtcNow.AddDays(-3));
        factory.SetProgress(userId, recentCourseId, 40m, factory.Clock.UtcNow.AddMinutes(1));
        var callsBefore = factory.Progress.CallCount;

        var response = await GetAsync(userId, "/api/enrollments/me?status=all&page=1&page_size=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PagedResult<MyEnrollmentResponse>>();
        Assert.NotNull(body);
        Assert.Equal(2, body.TotalCount);
        Assert.Equal(2, body.Items.Count);
        Assert.Equal("Recent course", body.Items[0].CourseTitle);
        Assert.Equal("Old course", body.Items[1].CourseTitle);
        Assert.Equal(40m, body.Items[0].ProgressPercent);
        Assert.Equal(1, factory.Progress.CallCount - callsBefore);
    }

    [Fact]
    public async Task GetMyEnrollments_CompletedFilterUsesProgressCompletion()
    {
        var userId = Guid.NewGuid();
        var completedCourseId = Guid.NewGuid();
        var activeCourseId = Guid.NewGuid();
        factory.SeedCourse(completedCourseId, Guid.NewGuid());
        factory.SeedCourse(activeCourseId, Guid.NewGuid());
        await factory.SeedEnrollmentAsync(userId, completedCourseId);
        await factory.SeedEnrollmentAsync(userId, activeCourseId);
        factory.SetProgress(userId, completedCourseId, 100m, completedAt: factory.Clock.UtcNow.AddHours(-1));
        factory.SetProgress(userId, activeCourseId, 30m);

        var completed = await GetAsync(userId, "/api/enrollments/me?status=completed");
        var inProgress = await GetAsync(userId, "/api/enrollments/me?status=in_progress");

        var completedBody = await completed.Content.ReadFromJsonAsync<PagedResult<MyEnrollmentResponse>>();
        var inProgressBody = await inProgress.Content.ReadFromJsonAsync<PagedResult<MyEnrollmentResponse>>();
        Assert.NotNull(completedBody);
        Assert.NotNull(inProgressBody);
        Assert.Single(completedBody.Items);
        Assert.Equal(completedCourseId, completedBody.Items[0].CourseId);
        Assert.Single(inProgressBody.Items);
        Assert.Equal(activeCourseId, inProgressBody.Items[0].CourseId);
    }

    [Fact]
    public async Task GetMyEnrollments_PaginationAndInvalidStatus()
    {
        var userId = Guid.NewGuid();
        for (var i = 0; i < 3; i++)
        {
            var courseId = Guid.NewGuid();
            factory.SeedCourse(courseId, Guid.NewGuid());
            await factory.SeedEnrollmentAsync(userId, courseId);
            factory.SetProgress(userId, courseId, i * 10m, factory.Clock.UtcNow.AddMinutes(-i));
        }

        var page1 = await GetAsync(userId, "/api/enrollments/me?page=1&page_size=2");
        var page2 = await GetAsync(userId, "/api/enrollments/me?page=2&page_size=2");
        var invalid = await GetAsync(userId, "/api/enrollments/me?status=unknown");

        var body1 = await page1.Content.ReadFromJsonAsync<PagedResult<MyEnrollmentResponse>>();
        var body2 = await page2.Content.ReadFromJsonAsync<PagedResult<MyEnrollmentResponse>>();
        Assert.NotNull(body1);
        Assert.NotNull(body2);
        Assert.Equal(3, body1.TotalCount);
        Assert.Equal(2, body1.TotalPages);
        Assert.Equal(2, body1.Items.Count);
        Assert.Single(body2.Items);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);
    }

    private async Task<HttpResponseMessage> GetAsync(Guid userId, string url)
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return await client.GetAsync(url);
    }
}
