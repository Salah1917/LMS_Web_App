using NetArchTest.Rules;

namespace Lms.ArchitectureTests;

public sealed class ModuleIsolationTests
{
    public static TheoryData<string, string[]> ModuleDependencies()
    {
        var data = new TheoryData<string, string[]>();

        foreach (var module in Modules.Names)
        {
            data.Add(module, Modules.ForbiddenFor(module));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ModuleDependencies))]
    public void Module_does_not_reference_another_module_or_the_api(
        string module,
        string[] forbidden)
    {
        var result = Types.InAssembly(Modules.Load(module))
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            result.IsSuccessful
                ? null
                : string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }

    [Fact]
    public void Shared_kernel_does_not_reference_modules_or_the_api()
    {
        var forbidden = Modules.Names
            .Select(Modules.AssemblyName)
            .Append("Lms.Api")
            .ToArray();

        var result = Types.InAssembly(typeof(Lms.SharedKernel.Domain.Entity<>).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            result.IsSuccessful
                ? null
                : string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }
}