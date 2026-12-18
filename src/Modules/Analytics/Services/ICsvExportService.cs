using Lms.Modules.Analytics.Contracts;
using System.Text;

namespace Lms.Modules.Analytics.Services;

/// <summary>
/// Seam for exporting analytics data to CSV. Keeps serialization concerns out
/// of the domain and application layers.
/// </summary>
public interface ICsvExportService
{
    /// <summary>Serializes a list of student summaries to CSV text.</summary>
    string ExportStudentsToCsv(IReadOnlyList<StudentSummary> students);
}

/// <summary>Default CSV export implementation.</summary>
public sealed class CsvExportService : ICsvExportService
{
    public string ExportStudentsToCsv(IReadOnlyList<StudentSummary> students)
    {
        var builder = new StringBuilder();
        builder.AppendLine("user_id,name,avatar_url,course_id,progress_percent,last_active_at");

        foreach (var student in students)
        {
            builder.Append(Escape(student.UserId.ToString()));
            builder.Append(',');
            builder.Append(Escape(student.Name ?? string.Empty));
            builder.Append(',');
            builder.Append(Escape(student.AvatarUrl ?? string.Empty));
            builder.Append(',');
            builder.Append(Escape(student.CourseId.ToString()));
            builder.Append(',');
            builder.Append(student.ProgressPercent.ToString("0.##"));
            builder.Append(',');
            builder.Append(student.LastActiveAt.HasValue
                ? Escape(student.LastActiveAt.Value.ToString("o"))
                : string.Empty);
            builder.AppendLine();
        }

        return builder.ToString();
    }

    private static string Escape(string value)
    {
        var needsQuotes = value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r');
        if (!needsQuotes)
        {
            return value;
        }

        return '"' + value.Replace("\"", "\"\"") + '"';
    }
}
