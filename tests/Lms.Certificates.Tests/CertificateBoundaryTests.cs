using System.Reflection;
using Lms.Modules.Certificates;

namespace Lms.Certificates.Tests;

public sealed class CertificateBoundaryTests
{
    [Fact]
    public void Certificates_module_does_not_reference_other_modules_or_the_api()
    {
        var forbidden = new[]
        {
            "Lms.Modules.Auth",
            "Lms.Modules.Users",
            "Lms.Modules.Courses",
            "Lms.Modules.Media",
            "Lms.Modules.Enrollment",
            "Lms.Modules.Payments",
            "Lms.Modules.Progress",
            "Lms.Modules.Quizzes",
            "Lms.Modules.Notifications",
            "Lms.Modules.Analytics",
            "Lms.Api"
        };

        var references = typeof(ICertificatesApi).Assembly
            .GetReferencedAssemblies()
            .Select(assembly => assembly.Name!)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Empty(references.Intersect(forbidden));
    }

    [Fact]
    public void Public_facade_is_public_and_exposes_only_public_types()
    {
        var facade = typeof(ICertificatesApi);

        Assert.True(facade.IsPublic);
        Assert.All(facade.GetMethods(), method =>
        {
            Assert.True(IsPublicContract(method.ReturnType), method.ReturnType.ToString());
            Assert.All(method.GetParameters(), parameter =>
                Assert.True(IsPublicContract(parameter.ParameterType), parameter.ParameterType.ToString()));
        });
    }

    private static bool IsPublicContract(Type type)
    {
        if (!type.IsPublic && !type.IsNestedPublic)
        {
            return false;
        }

        return type.IsGenericType
            ? type.GetGenericArguments().All(IsPublicContract)
            : true;
    }
}