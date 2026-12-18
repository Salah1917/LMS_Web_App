using System.Net;
using System.Net.Http.Json;
using Lms.Modules.Analytics.Contracts;
using Lms.SharedKernel.Events;

namespace Lms.Analytics.Tests.Integration;

public sealed class AnalyticsApiTests : AnalyticsTestBase
{
    protected override AnalyticsApiFactory Factory { get; } = new();

    private static readonly Guid InstructorId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid StudentId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid CourseId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Fact]
    public async Task Get_instructor_overview_returns_200_for_instructor()
    {
        await Factory.PublishAsync(new CourseEnrolled(
            Guid.NewGuid(), StudentId, CourseId, Factory.Clock.UtcNow));
        await Factory.PublishAsync(new CoursePublished(
            CourseId, InstructorId, "Test Course", "test-course", Factory.Clock.UtcNow));

        var response = await ClientFor(InstructorId, "instructor").GetAsync("/api/instructor/analytics/overview");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var overview = await ReadAsync<InstructorOverviewResponse>(response);
        Assert.Equal(1, overview.TotalStudents);
        Assert.Equal(1, overview.TotalCourses);
    }

    [Fact]
    public async Task Get_instructor_overview_returns_403_for_student()
    {
        var response = await ClientFor(StudentId, "student").GetAsync("/api/instructor/analytics/overview");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_instructor_overview_returns_401_without_auth()
    {
        var client = Factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/instructor/analytics/overview")).StatusCode);
    }

    [Fact]
    public async Task Get_course_analytics_returns_200_for_owner()
    {
        await Factory.PublishAsync(new CoursePublished(
            CourseId, InstructorId, "Test Course", "test-course", Factory.Clock.UtcNow));

        var response = await ClientFor(InstructorId, "instructor").GetAsync(
            $"/api/instructor/analytics/courses/{CourseId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var analytics = await ReadAsync<CourseAnalyticsResponse>(response);
        Assert.Equal(CourseId, analytics.CourseId);
    }

    [Fact]
    public async Task Get_course_analytics_returns_403_for_non_owner()
    {
        await Factory.PublishAsync(new CoursePublished(
            CourseId, InstructorId, "Test Course", "test-course", Factory.Clock.UtcNow));

        var response = await ClientFor(Guid.Parse("99999999-9999-9999-9999-999999999999"), "instructor").GetAsync(
            $"/api/instructor/analytics/courses/{CourseId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_course_analytics_returns_404_when_not_found()
    {
        var response = await ClientFor(InstructorId, "instructor").GetAsync(
            $"/api/instructor/analytics/courses/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Get_course_students_returns_paginated_list_for_owner()
    {
        await Factory.PublishAsync(new CourseEnrolled(
            Guid.NewGuid(), StudentId, CourseId, Factory.Clock.UtcNow));
        await Factory.PublishAsync(new CoursePublished(
            CourseId, InstructorId, "Test Course", "test-course", Factory.Clock.UtcNow));

        var response = await ClientFor(InstructorId, "instructor").GetAsync(
            $"/api/instructor/analytics/courses/{CourseId}/students");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await ReadAsync<StudentListResponse>(response);
        Assert.Single(list.Data);
        Assert.Equal(StudentId, list.Data[0].UserId);
        Assert.Equal(1, list.TotalCount);
    }

    [Fact]
    public async Task Get_course_students_supports_search()
    {
        await Factory.PublishAsync(new CourseEnrolled(
            Guid.NewGuid(), StudentId, CourseId, Factory.Clock.UtcNow));
        await Factory.PublishAsync(new CoursePublished(
            CourseId, InstructorId, "Test Course", "test-course", Factory.Clock.UtcNow));

        Factory.StudentProfiles.Set(StudentId, "Alice Student");

        var response = await ClientFor(InstructorId, "instructor").GetAsync(
            $"/api/instructor/analytics/courses/{CourseId}/students?search=Alice");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await ReadAsync<StudentListResponse>(response);
        Assert.Single(list.Data);
    }

    [Fact]
    public async Task Get_course_students_returns_422_for_invalid_page_size()
    {
        await Factory.PublishAsync(new CoursePublished(
            CourseId, InstructorId, "Test Course", "test-course", Factory.Clock.UtcNow));

        var response = await ClientFor(InstructorId, "instructor").GetAsync(
            $"/api/instructor/analytics/courses/{CourseId}/students?pageSize=0");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Get_course_students_csv_export_returns_csv()
    {
        await Factory.PublishAsync(new CourseEnrolled(
            Guid.NewGuid(), StudentId, CourseId, Factory.Clock.UtcNow));
        await Factory.PublishAsync(new CoursePublished(
            CourseId, InstructorId, "Test Course", "test-course", Factory.Clock.UtcNow));

        Factory.StudentProfiles.Set(StudentId, "Alice Student");

        var response = await ClientFor(InstructorId, "instructor").GetAsync(
            $"/api/instructor/analytics/courses/{CourseId}/students?format=csv");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        var csv = await response.Content.ReadAsStringAsync();
        Assert.Contains("user_id", csv);
        Assert.Contains("Alice Student", csv);
    }

    [Fact]
    public async Task Get_admin_platform_stats_returns_200_for_admin()
    {
        var response = await ClientFor(InstructorId, "admin").GetAsync("/api/admin/analytics");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_admin_platform_stats_returns_403_for_non_admin()
    {
        var response = await ClientFor(InstructorId, "instructor").GetAsync("/api/admin/analytics");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
