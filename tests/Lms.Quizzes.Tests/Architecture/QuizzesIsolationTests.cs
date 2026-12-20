using NetArchTest.Rules;

namespace Lms.Quizzes.Tests.Architecture;

public class QuizzesIsolationTests
{
    [Fact]
    public void Quizzes_depends_only_on_shared_kernel_and_frameworks()
    {
        var assembly = typeof(Lms.Modules.Quizzes.IQuizzesApi).Assembly;
        var forbiddenModules = new[]
        {
            "Lms.Api", "Lms.Modules.Auth", "Lms.Modules.Users", "Lms.Modules.Courses",
            "Lms.Modules.Media", "Lms.Modules.Enrollment", "Lms.Modules.Payments",
            "Lms.Modules.Progress", "Lms.Modules.Certificates", "Lms.Modules.Notifications",
            "Lms.Modules.Analytics"
        };

        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbiddenModules)
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(Environment.NewLine, result.FailingTypeNames ?? []));
    }
}
