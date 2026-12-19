using Lms.Modules.Auth.Data;
using Lms.Modules.Auth.Security;
using Lms.Modules.Auth.Services;
using Lms.SharedKernel.Accounts;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lms.Modules.Auth;

/// <summary>
/// Registers Auth persistence, token services, the application facade, and
/// MediatR notifications. <c>Lms.Api</c> calls this from its composition root.
/// </summary>
public static class AuthServiceCollectionExtensions
{
    public static IServiceCollection AddAuthModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=LmsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        services.AddDbContext<AuthDbContext>(options => options.UseSqlServer(connectionString));
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<TokenHasher>();
        services.AddSingleton<AccessTokenService>();
        services.AddScoped<AuthManager>();
        services.AddScoped<IAuthApi>(provider => provider.GetRequiredService<AuthManager>());
        services.AddScoped<IUserAccountManager, AuthAccountManager>();
        services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(AuthDbContext).Assembly));

        return services;
    }
}