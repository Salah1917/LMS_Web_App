using Lms.Modules.Certificates.Contracts;

namespace Lms.Certificates.Tests;

public sealed class CertificateApiTests : CertificatesTestBase
{
    private readonly CertificatesApiFactory _factory = new();

    protected override CertificatesApiFactory Factory => _factory;

    [Fact]
    public async Task List_returns_only_current_users_certificates()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        _factory.Metadata.Set(owner, courseId, "Alice Smith", "C# Fundamentals", "Bob Instructor");
        _factory.Metadata.Set(other, courseId, "Carol White", "C# Fundamentals", "Bob Instructor");

        await _factory.PublishCourseCompletedAsync(owner, courseId);
        await _factory.PublishCourseCompletedAsync(other, courseId);

        var response = await ClientFor(owner).GetAsync("/api/certificates/me");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);

        var certificates = await ReadAsync<List<CertificateResponse>>(response);
        var certificate = Assert.Single(certificates);
        Assert.Equal("Alice Smith", certificate.StudentName);
        Assert.Equal("C# Fundamentals", certificate.CourseTitle);

        var otherCertificates = await ReadAsync<List<CertificateResponse>>(
            await ClientFor(other).GetAsync("/api/certificates/me"));
        var otherCertificate = Assert.Single(otherCertificates);
        Assert.Equal("Carol White", otherCertificate.StudentName);
        Assert.NotEqual(certificate.Id, otherCertificate.Id);
    }

    [Fact]
    public async Task List_is_empty_when_user_has_no_certificates()
    {
        var response = await ClientFor(Guid.NewGuid()).GetAsync("/api/certificates/me");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);

        var certificates = await ReadAsync<List<CertificateResponse>>(response);
        Assert.Empty(certificates);
    }

    [Fact]
    public async Task List_requires_authentication()
    {
        using var anonymous = Factory.CreateClient();
        var response = await anonymous.GetAsync("/api/certificates/me");
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Download_returns_short_lived_signed_url_for_owner()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        _factory.Metadata.Set(userId, courseId, "Alice Smith", "C# Fundamentals", "Bob Instructor");
        await _factory.PublishCourseCompletedAsync(userId, courseId);

        var certificate = Assert.Single(await _factory.GetCertificatesAsync(userId));
        var response = await ClientFor(userId).GetAsync($"/api/certificates/{certificate.Id}/download");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);

        var body = await ReadAsync<CertificateDownloadResponse>(response);
        Assert.Contains("expires=", body.Url);
        Assert.Contains("signature=", body.Url);
        Assert.True(body.ExpiresAt > DateTimeOffset.UtcNow);
        Assert.True(body.ExpiresAt <= DateTimeOffset.UtcNow.AddMinutes(16));
    }

    [Fact]
    public async Task Download_returns_403_for_non_owner()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        _factory.Metadata.Set(owner, courseId, "Alice Smith", "C# Fundamentals", "Bob Instructor");
        await _factory.PublishCourseCompletedAsync(owner, courseId);

        var certificate = Assert.Single(await _factory.GetCertificatesAsync(owner));
        var response = await ClientFor(other).GetAsync($"/api/certificates/{certificate.Id}/download");

        Assert.Equal(System.Net.HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Download_returns_404_for_unknown_certificate()
    {
        var userId = Guid.NewGuid();
        var response = await ClientFor(userId).GetAsync($"/api/certificates/{Guid.NewGuid()}/download");
        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Download_requires_authentication()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        _factory.Metadata.Set(userId, courseId, "Alice Smith", "C# Fundamentals", "Bob Instructor");
        await _factory.PublishCourseCompletedAsync(userId, courseId);

        var certificate = Assert.Single(await _factory.GetCertificatesAsync(userId));
        using var anonymous = Factory.CreateClient();
        var response = await anonymous.GetAsync($"/api/certificates/{certificate.Id}/download");
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Verify_returns_certificate_details_for_known_code()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        _factory.Metadata.Set(userId, courseId, "Alice Smith", "C# Fundamentals", "Bob Instructor");
        await _factory.PublishCourseCompletedAsync(userId, courseId);

        var certificate = Assert.Single(await _factory.GetCertificatesAsync(userId));
        using var anonymous = Factory.CreateClient();
        var response = await anonymous.GetAsync($"/api/certificates/verify/{certificate.VerificationCode}");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsync<CertificateVerificationResponse>(response);
        Assert.True(body.Valid);
        Assert.Equal("Alice Smith", body.StudentName);
        Assert.Equal("C# Fundamentals", body.CourseTitle);
        Assert.Equal(certificate.IssuedAt, body.IssuedAt);
    }

    [Fact]
    public async Task Verify_normalizes_code_case()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        _factory.Metadata.Set(userId, courseId, "Alice Smith", "C# Fundamentals", "Bob Instructor");
        await _factory.PublishCourseCompletedAsync(userId, courseId);

        var certificate = Assert.Single(await _factory.GetCertificatesAsync(userId));
        using var anonymous = Factory.CreateClient();
        var response = await anonymous.GetAsync(
            $"/api/certificates/verify/{certificate.VerificationCode.ToLowerInvariant()}");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsync<CertificateVerificationResponse>(response);
        Assert.True(body.Valid);
    }

    [Fact]
    public async Task Verify_returns_valid_false_for_unknown_code()
    {
        using var anonymous = Factory.CreateClient();
        var response = await anonymous.GetAsync("/api/certificates/verify/ABCDEFGHIJKL");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsync<CertificateVerificationResponse>(response);
        Assert.False(body.Valid);
        Assert.Null(body.StudentName);
        Assert.Null(body.CourseTitle);
        Assert.Null(body.IssuedAt);
    }
}