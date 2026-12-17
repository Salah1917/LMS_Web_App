using Lms.Modules.Auth;
using Lms.Modules.Auth.Data;
using Lms.Modules.Auth.Events;
using Lms.Modules.Auth.Security;
using Lms.Modules.Auth.Services;
using Lms.Modules.Users;
using Lms.Modules.Users.Data;
using Lms.Modules.Users.Services;
using Lms.SharedKernel.Accounts;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace Lms.Users.Tests.Infrastructure;

public sealed class UsersApiFactory : WebApplicationFactory<Program>
{
    private readonly string _authDatabaseName = $"LmsAuthTests_{Guid.NewGuid():N}";
    private readonly string _usersDatabaseName = $"LmsUsersTests_{Guid.NewGuid():N}";

    public OtpCapture Otps { get; } = new();
    public ResetTokenCapture ResetTokens { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = "integration-test-secret-key-at-least-32-bytes",
                ["Jwt:Issuer"] = "LMS",
                ["Jwt:Audience"] = "LMS",
                ["Jwt:AccessTokenExpiryMinutes"] = "15",
                ["Jwt:RefreshTokenExpiryDays"] = "7"
            });
        });

        builder.ConfigureTestServices(services =>
        {
            // Configure Auth module with InMemory database
            services.AddDbContext<AuthDbContext>(options => options.UseInMemoryDatabase(_authDatabaseName));
            services.Configure<JwtOptions>(options =>
            {
                options.Secret = "integration-test-secret-key-at-least-32-bytes";
                options.Issuer = "LMS";
                options.Audience = "LMS";
                options.AccessTokenExpiryMinutes = 15;
                options.RefreshTokenExpiryDays = 7;
            });
            services.AddSingleton<TokenHasher>();
            services.AddSingleton<AccessTokenService>();
            services.AddScoped<AuthManager>();
            services.AddScoped<IAuthApi>(provider => provider.GetRequiredService<AuthManager>());
            services.AddScoped<IUserAccountManager, AuthAccountManager>();

            // Configure Users module with InMemory database
            services.AddDbContext<UsersDbContext>(options => options.UseInMemoryDatabase(_usersDatabaseName));
            services.AddMemoryCache();
            services.AddSingleton<InstructorProfileCache>();
            services.AddScoped<IUsersRepository, UsersRepository>();
            services.AddScoped<UsersManager>();
            services.AddScoped<IUsersApi>(provider => provider.GetRequiredService<UsersManager>());

            // Register MediatR for both assemblies
            services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssembly(typeof(AuthDbContext).Assembly);
                cfg.RegisterServicesFromAssembly(typeof(UsersDbContext).Assembly);
            });

            // Register controllers
            services.AddControllers()
                .AddApplicationPart(typeof(AuthManager).Assembly)
                .AddApplicationPart(typeof(UsersManager).Assembly);

            // Add authorization policies
            services.AddAuthAuthorization();

            // Configure JWT authentication
            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer();

            services
                .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<JwtOptions>>((bearerOptions, jwtOptions) =>
                {
                    bearerOptions.MapInboundClaims = false;
                    bearerOptions.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwtOptions.Value.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwtOptions.Value.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Value.Secret)),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.FromSeconds(30)
                    };
                });

            services.AddSingleton(Otps);
            services.AddSingleton(ResetTokens);
            services.AddScoped<INotificationHandler<OtpRequested>, OtpCaptureHandler>();
            services.AddScoped<INotificationHandler<PasswordResetRequested>, ResetTokenCaptureHandler>();
        });
    }
}

public sealed record CapturedOtp(string Email, string Code, DateTimeOffset ExpiresAt);

public sealed class OtpCapture
{
    private readonly List<CapturedOtp> _codes = [];

    public void Add(CapturedOtp otp) => _codes.Add(otp);

    public string LatestFor(string email) =>
        _codes.LastOrDefault(code => string.Equals(code.Email, email, StringComparison.OrdinalIgnoreCase))?.Code
        ?? throw new InvalidOperationException($"No OTP captured for {email}.");
}

public sealed class OtpCaptureHandler : INotificationHandler<OtpRequested>
{
    private readonly OtpCapture _capture;

    public OtpCaptureHandler(OtpCapture capture) => _capture = capture;

    public Task Handle(OtpRequested notification, CancellationToken cancellationToken)
    {
        _capture.Add(new CapturedOtp(notification.Email, notification.OtpCode, notification.ExpiresAt));
        return Task.CompletedTask;
    }
}

public sealed record CapturedResetToken(string Email, string Token, DateTimeOffset ExpiresAt);

public sealed class ResetTokenCapture
{
    private readonly List<CapturedResetToken> _tokens = [];

    public void Add(CapturedResetToken token) => _tokens.Add(token);

    public string LatestFor(string email) =>
        _tokens.LastOrDefault(token => string.Equals(token.Email, email, StringComparison.OrdinalIgnoreCase))?.Token
        ?? throw new InvalidOperationException($"No reset token captured for {email}.");
}

public sealed class ResetTokenCaptureHandler : INotificationHandler<PasswordResetRequested>
{
    private readonly ResetTokenCapture _capture;

    public ResetTokenCaptureHandler(ResetTokenCapture capture) => _capture = capture;

    public Task Handle(PasswordResetRequested notification, CancellationToken cancellationToken)
    {
        _capture.Add(new CapturedResetToken(notification.Email, notification.ResetToken, notification.ExpiresAt));
        return Task.CompletedTask;
    }
}