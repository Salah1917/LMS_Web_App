using Lms.Modules.Auth.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Lms.Modules.Auth;

/// <summary>
/// Authorization policies for Auth-protected surfaces. Roles are read from the
/// validated token, and tokens are issued with roles loaded from the database
/// at login/refresh time.
/// </summary>
public static class AuthAuthorizationExtensions
{
    public const string AdminPolicy = "Admin";

    public const string InstructorPolicy = "Instructor";

    public static IServiceCollection AddAuthAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AdminPolicy, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim("role", UserRoles.Admin));

            options.AddPolicy(InstructorPolicy, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context =>
                    context.User.HasClaim("role", UserRoles.Instructor) ||
                    context.User.HasClaim("role", UserRoles.Admin)));
        });

        return services;
    }
}