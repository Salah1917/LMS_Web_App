using System.Reflection;
using System.Runtime.Versioning;

namespace Lms.ArchitectureTests;

public sealed class PublicApiSeamTests
{
    public static TheoryData<string, string> ModuleInterfaces()
    {
        var data = new TheoryData<string, string>();

        foreach (var module in Modules.Names)
        {
            data.Add(module, $"I{module}Api");
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ModuleInterfaces))]
    public void Module_exposes_a_public_api_facade(string module, string interfaceName)
    {
        var assembly = Modules.Load(module);
        var type = assembly.GetTypes().FirstOrDefault(
            candidate => candidate.Name == interfaceName && candidate.IsInterface);

        Assert.NotNull(type);
        Assert.True(type!.IsPublic);
    }

    [Fact]
    public void All_modules_target_net10()
    {
        foreach (var module in Modules.Names)
        {
            var framework = Modules.Load(module)
                .GetCustomAttributes<TargetFrameworkAttribute>()
                .Single()
                .FrameworkName;

            Assert.Equal(".NETCoreApp,Version=v10.0", framework);
        }
    }
}