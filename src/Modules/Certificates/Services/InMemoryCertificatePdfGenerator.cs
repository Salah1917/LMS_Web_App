using System.Text;

namespace Lms.Modules.Certificates.Services;

/// <summary>
/// Dependency-free PDF generator used when no PDF library is registered. It
/// produces a minimal but valid PDF; production can replace it with QuestPDF or
/// an enqueueable rendering job.
/// </summary>
public sealed class InMemoryCertificatePdfGenerator : ICertificatePdfGenerator
{
    public Task<byte[]> GenerateAsync(CertificatePdfRequest request, CancellationToken cancellationToken = default)
    {
        var content = string.Join('\n',
            "Certificate of Completion",
            $"Student: {request.StudentName}",
            $"Course: {request.CourseTitle}",
            $"Instructor: {request.InstructorName}",
            $"Completion: {request.CompletionPercent:0.00}%",
            $"Completed: {request.CompletedAt:yyyy-MM-dd}",
            $"Issued: {request.IssuedAt:yyyy-MM-dd}",
            $"Verification code: {request.VerificationCode}",
            $"Certificate ID: {request.CertificateId}");

        return Task.FromResult(BuildPdf(content));
    }

    private static byte[] BuildPdf(string content)
    {
        var stream = Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(content));
        var escaped = stream.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        var text = $"BT /F1 14 Tf 72 720 Td 14 TL 0 1 Td ({escaped}) Tj ET";
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {Encoding.UTF8.GetByteCount(text)} >>\nstream\n{text}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
        };

        var builder = new StringBuilder("%PDF-1.4\n");
        var offsets = new int[objects.Length + 1];
        for (var index = 0; index < objects.Length; index++)
        {
            offsets[index + 1] = builder.Length;
            builder.Append(index + 1).Append(" 0 obj\n").Append(objects[index]).Append("\nendobj\n");
        }

        var xrefPosition = builder.Length;
        builder.Append("xref\n0 ").Append(objects.Length + 1).Append('\n');
        builder.Append("0000000000 65535 f \n");
        for (var index = 1; index <= objects.Length; index++)
        {
            builder.Append(offsets[index].ToString("D10")).Append(" 00000 n \n");
        }

        builder.Append("trailer\n<< /Size ").Append(objects.Length + 1).Append(" /Root 1 0 R >>\n");
        builder.Append("startxref\n").Append(xrefPosition).Append("\n%%EOF");

        return Encoding.UTF8.GetBytes(builder.ToString());
    }
}