using Lms.Modules.Enrollment;
using NetArchTest.Rules;
using Xunit;

namespace Lms.Enrollment.Tests;

public sealed class EnrollmentArchitectureTests
{
    [Fact]
    public void Enrollment_module_references_no_other_module_or_the_api()
    {
        var forbidden = new[]
        {
            "Auth", "Users", "Courses", "Media", "Payments", "Progress",
            "Quizzes", "Certificates", "Notifications", "Analytics"
        }
        .Select(module => $"Lms.Modules.{module}")
        .Append("Lms.Api")
        .ToArray();

        var result = Types.InAssembly(typeof(IEnrollmentApi).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }

    [Fact]
    public void Enrollment_exposes_public_facade()
    {
        var type = typeof(IEnrollmentApi).Assembly.GetTypes()
            .FirstOrDefault(candidate => candidate.Name == "IEnrollmentApi" && candidate.IsInterface);

        Assert.NotNull(type);
        Assert.True(type!.IsPublic);
    }
}
