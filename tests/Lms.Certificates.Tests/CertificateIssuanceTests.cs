using System.Text;
using Lms.Modules.Certificates.Contracts;

using Lms.SharedKernel.Common;

namespace Lms.Certificates.Tests;

public sealed class CertificateIssuanceTests : CertificatesTestBase
{
    private readonly CertificatesApiFactory _factory = new();

    protected override CertificatesApiFactory Factory => _factory;

    [Fact]
    public async Task Course_completed_issues_certificate_pdf_and_event()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        _factory.Metadata.Set(userId, courseId, "Alice Smith", "C# Fundamentals", "Bob Instructor");

        await _factory.PublishCourseCompletedAsync(userId, courseId, 100m);

        var certificate = await _factory.FindCertificateAsync(userId, courseId);
        Assert.NotNull(certificate);
        Assert.Equal("Alice Smith", certificate!.StudentName);
        Assert.Equal("C# Fundamentals", certificate.CourseTitle);
        Assert.Equal("Bob Instructor", certificate.InstructorName);
        Assert.Equal(100m, certificate.CompletionPercent);
        Assert.Equal(_factory.Clock.UtcNow, certificate.CompletedAt);
        Assert.Equal(_factory.Clock.UtcNow, certificate.IssuedAt);
        Assert.Equal(12, certificate.VerificationCode.Length);
        Assert.All(
            certificate.VerificationCode,
            character => Assert.Contains(character, "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"));

        Assert.Single(_factory.Storage.Files);
        Assert.True(Factory.Storage.Files.ContainsKey(certificate.PdfStorageKey));
        var pdf = Encoding.UTF8.GetString(Factory.Storage.Files[certificate.PdfStorageKey]);
        Assert.StartsWith("%PDF-1.4", pdf);
        Assert.Contains("Alice Smith", pdf);
        Assert.Contains(certificate.VerificationCode, pdf);

        var published = Assert.Single(_factory.Events.CertificateIssued);
        Assert.Equal(certificate.Id, published.CertificateId);
        Assert.Equal(userId, published.UserId);
        Assert.Equal(courseId, published.CourseId);
        Assert.Equal(certificate.VerificationCode, published.VerificationCode);
        Assert.Equal(certificate.IssuedAt, published.IssuedAt);
    }

    [Fact]
    public async Task Issuing_is_idempotent_for_repeated_completions()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        _factory.Metadata.Set(userId, courseId, "Alice Smith", "C# Fundamentals", "Bob Instructor");

        await _factory.PublishCourseCompletedAsync(userId, courseId);
        await _factory.PublishCourseCompletedAsync(userId, courseId);
        await _factory.PublishCourseCompletedAsync(userId, courseId);

        var certificates = await _factory.GetCertificatesAsync(userId);
        var certificate = Assert.Single(certificates);
        Assert.Single(_factory.Events.CertificateIssued);
        Assert.Single(_factory.Storage.Files);
        Assert.Equal(certificate.IssuedAt, _factory.Events.CertificateIssued.Single().IssuedAt);
    }

    [Fact]
    public async Task Required_quizzes_failure_blocks_issuance()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        _factory.RequiredQuizzes.Allow = false;
        _factory.RequiredQuizzes.Failure = new Error(
            "quizzes_required",
            "Required quizzes are not passed.",
            ErrorType.Validation);

        await _factory.PublishCourseCompletedAsync(userId, courseId);

        Assert.Empty(await _factory.GetCertificatesAsync(userId));
        Assert.Empty(_factory.Events.CertificateIssued);
        Assert.Empty(_factory.Storage.Files);
        Assert.Single(_factory.RequiredQuizzes.Calls);
    }

    [Fact]
    public async Task Issuance_snapshots_completion_percent_and_completion_time()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        _factory.Metadata.Set(userId, courseId, "Alice Smith", "C# Fundamentals", "Bob Instructor");

        await _factory.PublishCourseCompletedAsync(userId, courseId, 87.5m);

        var certificate = await _factory.FindCertificateAsync(userId, courseId);
        Assert.NotNull(certificate);
        Assert.Equal(87.5m, certificate!.CompletionPercent);
        Assert.Equal(_factory.Clock.UtcNow, certificate.CompletedAt);
        Assert.Equal(_factory.Clock.UtcNow, certificate.IssuedAt);
    }
}