using System.Reflection;

namespace Lms.ArchitectureTests;

internal static class Modules
{
    public static readonly string[] Names =
    [
        "Auth",
        "Users",
        "Courses",
        "Media",
        "Enrollment",
        "Payments",
        "Progress",
        "Quizzes",
        "Certificates",
        "Notifications",
        "Analytics"
    ];

    public static string AssemblyName(string module) => $"Lms.Modules.{module}";

    public static Assembly Load(string module) => Assembly.Load(AssemblyName(module));

    public static string[] ForbiddenFor(string module) =>
        Names.Where(name => name != module)
            .Select(AssemblyName)
            .Append("Lms.Api")
            .ToArray();
}