using NetArchTest.Rules;

namespace Lms.Progress.Tests.Architecture;

public sealed class ProgressIsolationTests
{
    private static readonly string[] Forbidden =
    [
        "Lms.Modules.Auth",
        "Lms.Modules.Users",
        "Lms.Modules.Courses",
        "Lms.Modules.Media",
        "Lms.Modules.Enrollment",
        "Lms.Modules.Payments",
        "Lms.Modules.Quizzes",
        "Lms.Modules.Certificates",
        "Lms.Modules.Notifications",
        "Lms.Modules.Analytics",
        "Lms.Modules.ExaminationSystem",
        "Lms.Api"
    ];

    [Fact]
    public void Progress_module_does_not_reference_other_modules_or_the_api()
    {
        var result = Types.InAssembly(typeof(Lms.Modules.Progress.IProgressApi).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(Forbidden)
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            result.IsSuccessful
                ? null
                : string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }
}