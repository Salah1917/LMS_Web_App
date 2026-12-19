using System.Linq;
using System.Net;
using Lms.Modules.Analytics.Contracts;
using Lms.SharedKernel.Events;

namespace Lms.Analytics.Tests.Integration;

public sealed class ObservabilityIntegrationTests : AnalyticsTestBase
{
    protected override AnalyticsApiFactory Factory { get; } = new();

    private static readonly Guid InstructorId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public async Task Correlation_id_is_echoed_on_response()
    {
        const string requestId = "req_test_correlation_123";
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Request-Id", requestId);

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(requestId, response.Headers.GetValues("X-Request-Id").First());
    }

    [Fact]
    public async Task Correlation_id_is_generated_when_not_supplied()
    {
        var client = Factory.CreateClient();
        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(response.Headers.GetValues("X-Request-Id").First());
        Assert.NotEmpty(response.Headers.GetValues("X-Request-Id").First());
    }

    [Fact]
    public async Task Health_endpoint_returns_200()
    {
        var client = Factory.CreateClient();
        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Ready_endpoint_returns_200()
    {
        var client = Factory.CreateClient();
        var response = await client.GetAsync("/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Metrics_endpoint_returns_200()
    {
        var client = Factory.CreateClient();
        var response = await client.GetAsync("/metrics");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("# HELP", body);
    }

    [Fact]
    public async Task Instructor_overview_is_accessible_for_authenticated_instructor()
    {
        await Factory.PublishAsync(new CourseEnrolled(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Factory.Clock.UtcNow));
        await Factory.PublishAsync(new CoursePublished(
            Guid.NewGuid(), InstructorId, "Test Course", "test-course", Factory.Clock.UtcNow));

        var response = await ClientFor(InstructorId, "instructor").GetAsync("/api/instructor/analytics/overview");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Instructor_overview_returns_401_without_auth()
    {
        var client = Factory.CreateClient();
        var response = await client.GetAsync("/api/instructor/analytics/overview");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
