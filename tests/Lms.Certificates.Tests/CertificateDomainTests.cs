using System.Text;
using Lms.Modules.Certificates.Domain;
using Lms.Modules.Certificates.Services;

namespace Lms.Certificates.Tests;

public sealed class CertificateDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
    private static readonly TestClock Clock = new(Now);

    [Fact]
    public void Issue_accepts_valid_input_and_normalizes_values()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var completedAt = Now.AddMinutes(-30);
        var issuedAt = Now;

        var result = Certificate.Issue(
            userId,
            courseId,
            "  Alice Smith  ",
            "  C# Fundamentals  ",
            "  Bob Instructor  ",
            87.5m,
            completedAt,
            issuedAt,
            "abc234def567",
            "certificates/a/b/c.pdf",
            "application/pdf",
            Clock);

        Assert.True(result.IsSuccess, result.Error?.Description);
        var certificate = result.Value;
        Assert.Equal("Alice Smith", certificate.StudentName);
        Assert.Equal("C# Fundamentals", certificate.CourseTitle);
        Assert.Equal("Bob Instructor", certificate.InstructorName);
        Assert.Equal("ABC234DEF567", certificate.VerificationCode);
        Assert.Equal(87.5m, certificate.CompletionPercent);
        Assert.Equal(completedAt, certificate.CompletedAt);
        Assert.Equal(issuedAt, certificate.IssuedAt);
        Assert.Equal(Now, certificate.CreatedAt);
        Assert.Equal(Now, certificate.UpdatedAt);
        Assert.Equal("certificates/a/b/c.pdf", certificate.PdfStorageKey);
        Assert.Equal("application/pdf", certificate.PdfContentType);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ABC123DEF45")]
    [InlineData("ABC123DEF4567")]
    [InlineData("ABC123DEF45!")]
    public void Issue_rejects_invalid_verification_codes(string code)
    {
        var result = Certificate.Issue(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Alice",
            "C#",
            "Bob",
            100m,
            Now,
            Now,
            code,
            "pdf.pdf",
            "application/pdf",
            Clock);

        Assert.False(result.IsSuccess);
        Assert.Equal("verification_code_invalid", result.Error!.Code);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    public void Issue_rejects_invalid_completion_percent(decimal percent)
    {
        var result = Certificate.Issue(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Alice",
            "C#",
            "Bob",
            percent,
            Now,
            Now,
            "ABC234DEF567",
            "pdf.pdf",
            "application/pdf",
            Clock);

        Assert.False(result.IsSuccess);
        Assert.Equal("completion_percent_invalid", result.Error!.Code);
    }

    [Fact]
    public void Issue_rejects_missing_or_oversized_names()
    {
        Assert.Equal(
            "student_name_required",
            Certificate.Issue(Guid.NewGuid(), Guid.NewGuid(), "  ", "C#", "Bob", 100m, Now, Now, "ABC234DEF567", "pdf.pdf", "application/pdf", Clock).Error!.Code);

        Assert.Equal(
            "course_title_required",
            Certificate.Issue(Guid.NewGuid(), Guid.NewGuid(), "Alice", "  ", "Bob", 100m, Now, Now, "ABC234DEF567", "pdf.pdf", "application/pdf", Clock).Error!.Code);

        Assert.Equal(
            "instructor_name_required",
            Certificate.Issue(Guid.NewGuid(), Guid.NewGuid(), "Alice", "C#", "  ", 100m, Now, Now, "ABC234DEF567", "pdf.pdf", "application/pdf", Clock).Error!.Code);

        Assert.Equal(
            "student_name_too_long",
            Certificate.Issue(Guid.NewGuid(), Guid.NewGuid(), new string('A', 201), "C#", "Bob", 100m, Now, Now, "ABC234DEF567", "pdf.pdf", "application/pdf", Clock).Error!.Code);
    }

    [Fact]
    public void Issue_rejects_invalid_pdf_reference()
    {
        Assert.Equal(
            "pdf_storage_key_required",
            Certificate.Issue(Guid.NewGuid(), Guid.NewGuid(), "Alice", "C#", "Bob", 100m, Now, Now, "ABC234DEF567", "  ", "application/pdf", Clock).Error!.Code);

        Assert.Equal(
            "pdf_content_type_invalid",
            Certificate.Issue(Guid.NewGuid(), Guid.NewGuid(), "Alice", "C#", "Bob", 100m, Now, Now, "ABC234DEF567", "pdf.pdf", "text/plain", Clock).Error!.Code);
    }

    [Fact]
    public void Verification_codes_are_12_base32_characters_and_collision_free_for_large_batches()
    {
        const int batchSize = 1_000;
        var codes = new HashSet<string>(StringComparer.Ordinal);

        for (var index = 0; index < batchSize; index++)
        {
            var code = CertificateCodes.Generate();
            Assert.Equal(12, code.Length);
            Assert.All(code, character => Assert.Contains(character, "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"));
            Assert.True(codes.Add(code));
        }

        Assert.Equal(batchSize, codes.Count);
    }
}

public sealed class CertificateStorageTests
{
    [Fact]
    public async Task In_memory_storage_saves_pdfs_and_returns_signed_urls()
    {
        var storage = new InMemoryCertificateStorage();
        var pdf = "%PDF-1.4\n% test certificate"u8.ToArray();
        var storageKey = "certificates/user/course/certificate.pdf";

        var savedKey = await storage.SavePdfAsync(storageKey, pdf);
        Assert.Equal(storageKey, savedKey);
        Assert.Equal(pdf, storage.Files[storageKey]);

        var signedUrl = await storage.CreateDownloadUrlAsync(storageKey, TimeSpan.FromMinutes(15));
        Assert.Contains("expires=", signedUrl.Url);
        Assert.Contains("signature=", signedUrl.Url);
        Assert.True(signedUrl.ExpiresAt > DateTimeOffset.UtcNow);
        Assert.True(signedUrl.ExpiresAt <= DateTimeOffset.UtcNow.AddMinutes(16));
    }

    [Fact]
    public async Task In_memory_pdf_generator_produces_a_valid_pdf_with_certificate_details()
    {
        var generator = new InMemoryCertificatePdfGenerator();
        var request = new CertificatePdfRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Alice Smith",
            "C# Fundamentals",
            "Bob Instructor",
            100m,
            DateTimeOffset.UnixEpoch,
            DateTimeOffset.UnixEpoch,
            "ABC234DEF567");

        var pdf = Encoding.UTF8.GetString(await generator.GenerateAsync(request));

        Assert.StartsWith("%PDF-1.4", pdf);
        Assert.Contains("Alice Smith", pdf);
        Assert.Contains("C# Fundamentals", pdf);
        Assert.Contains("ABC234DEF567", pdf);
    }
}