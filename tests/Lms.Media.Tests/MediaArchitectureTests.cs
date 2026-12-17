using Lms.Modules.Media;
using NetArchTest.Rules;
using Xunit;

namespace Lms.Media.Tests;

public sealed class MediaArchitectureTests
{
    [Fact]
    public void Media_module_references_no_other_module_or_the_api()
    {
        var forbidden = new[]
        {
            "Auth", "Users", "Courses", "Enrollment", "Payments", "Progress",
            "Quizzes", "Certificates", "Notifications", "Analytics"
        }
        .Select(module => $"Lms.Modules.{module}")
        .Append("Lms.Api")
        .ToArray();

        var result = Types.InAssembly(typeof(IMediaApi).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }

    [Fact]
    public void Media_exposes_public_facade()
    {
        var type = typeof(IMediaApi).Assembly.GetTypes()
            .FirstOrDefault(candidate => candidate.Name == "IMediaApi" && candidate.IsInterface);

        Assert.NotNull(type);
        Assert.True(type!.IsPublic);
    }
}
