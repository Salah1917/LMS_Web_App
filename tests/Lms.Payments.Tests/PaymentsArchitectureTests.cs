using Lms.Modules.Payments;
using NetArchTest.Rules;
using Xunit;

namespace Lms.Payments.Tests;

public sealed class PaymentsArchitectureTests
{
    [Fact]
    public void Payments_module_references_no_other_module_or_the_api()
    {
        var forbidden = new[]
        {
            "Auth", "Users", "Courses", "Media", "Enrollment", "Progress",
            "Quizzes", "Certificates", "Notifications", "Analytics"
        }
        .Select(module => $"Lms.Modules.{module}")
        .Append("Lms.Api")
        .ToArray();

        var result = Types.InAssembly(typeof(IPaymentsApi).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }

    [Fact]
    public void Payments_exposes_public_facade()
    {
        var type = typeof(IPaymentsApi).Assembly.GetTypes()
            .FirstOrDefault(candidate => candidate.Name == "IPaymentsApi" && candidate.IsInterface);

        Assert.NotNull(type);
        Assert.True(type!.IsPublic);
    }

    [Fact]
    public void Shared_kernel_does_not_reference_payments_or_other_modules()
    {
        var forbidden = new[]
        {
            "Auth", "Users", "Courses", "Media", "Enrollment", "Payments", "Progress",
            "Quizzes", "Certificates", "Notifications", "Analytics"
        }
        .Select(module => $"Lms.Modules.{module}")
        .Append("Lms.Api")
        .ToArray();

        var result = Types.InAssembly(typeof(Lms.SharedKernel.Domain.Entity<>).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }
}
