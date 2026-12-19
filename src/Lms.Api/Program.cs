using System.Text;
using Lms.Modules.Auth;
using Lms.Modules.Auth.Services;
using Lms.Modules.Certificates;
using Lms.Modules.Certificates.Services;
using Lms.Modules.Courses;
using Lms.Modules.Courses.Services;
using Lms.Modules.Enrollment;
using Lms.Modules.Enrollment.Services;
using Lms.Modules.Media;
using Lms.Modules.Media.Services;
using Lms.Modules.Notifications;
using Lms.Modules.Notifications.Services;
using Lms.Modules.Analytics;
using Lms.Modules.Analytics.Services;
using Lms.Api.Analytics;
using Lms.Modules.Payments;
using Lms.Modules.Payments.Services;
using Lms.Api.Progress;
using Lms.Api.Certificates;
using Lms.Modules.Progress;
using Lms.Modules.Progress.Services;
using Lms.Modules.Users;
using Lms.Modules.Users.Services;
using Lms.SharedKernel.Correlation;
using Lms.SharedKernel.Middleware;
using Lms.SharedKernel.Time;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// Configure structured logging with correlation ID enrichment.
builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("System", LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .WriteTo.Console(
            outputTemplate:
            "[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId} {SourceContext} {Message:lj}{NewLine}{Exception}"
        );
});

builder.Services.AddProblemDetails();
builder.Services
    .AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live", "ready"]);
builder.Services.AddSingleton<IClock, SystemClock>();

// Correlation services: ambient request-id context propagated through logs.
builder.Services.AddSingleton<ICorrelationContext, CorrelationContext>();
builder.Services.AddSingleton<ICorrelationIdFactory, CorrelationIdFactory>();

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddAuthModule(builder.Configuration);
    builder.Services.AddAuthAuthorization();
    builder.Services.AddUsersModule(builder.Configuration);
    builder.Services.AddCoursesModule(builder.Configuration);
    builder.Services.AddMediaModule(builder.Configuration);
    builder.Services.AddEnrollmentModule(builder.Configuration);
    builder.Services.AddPaymentsModule(builder.Configuration);
    builder.Services.AddProgressModule(builder.Configuration);
    builder.Services.AddProgressIntegration();
    builder.Services.AddCertificatesModule(builder.Configuration);
    builder.Services.AddCertificatesIntegration();
    builder.Services.AddNotificationsModule(builder.Configuration);
    builder.Services.AddAnalyticsModule(builder.Configuration);
    builder.Services.AddAnalyticsIntegration();
    builder.Services.AddControllers()
        .AddApplicationPart(typeof(AuthManager).Assembly)
        .AddApplicationPart(typeof(UsersManager).Assembly)
        .AddApplicationPart(typeof(CoursesManager).Assembly)
        .AddApplicationPart(typeof(MediaManager).Assembly)
        .AddApplicationPart(typeof(EnrollmentManager).Assembly)
        .AddApplicationPart(typeof(PaymentsManager).Assembly)
        .AddApplicationPart(typeof(ProgressManager).Assembly)
        .AddApplicationPart(typeof(CertificatesManager).Assembly)
        .AddApplicationPart(typeof(NotificationsManager).Assembly)
        .AddApplicationPart(typeof(AnalyticsManager).Assembly);

    var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
    if (string.IsNullOrWhiteSpace(jwt.Secret))
    {
        throw new InvalidOperationException("Jwt:Secret must be configured.");
    }

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer();

    builder.Services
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
}
else
{
    // In Testing environment, tests will configure Auth and Users modules
    builder.Services.AddControllers()
        .AddApplicationPart(typeof(AuthManager).Assembly);
}

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddOpenApi();
}

var app = builder.Build();

app.UseExceptionHandler();
// Correlation ID middleware: assigns/propagates X-Request-Id, echoes on response,
// enriches Serilog log context. Placed early in the pipeline.
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.MapGet("/", () => Results.Ok(new { service = "LMS API", status = "ok" }));
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("live")
});
app.MapHealthChecks("/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready")
});

// Module endpoint groups and DI registrations are added as each module lands.
app.Run();

public partial class Program;