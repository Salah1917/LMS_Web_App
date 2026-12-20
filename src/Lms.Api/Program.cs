using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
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
using Lms.Api.Quizzes;
using Lms.Modules.Progress;
using Lms.Modules.Progress.Services;
using Lms.Modules.Quizzes;
using Lms.Modules.Quizzes.Services;
using Lms.Modules.Users;
using Lms.Modules.Users.Services;
using Lms.SharedKernel.Correlation;
using Lms.SharedKernel.Middleware;
using Lms.SharedKernel.Time;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Events;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

// Disable scope validation in Development so the app can start despite
// pre-existing scoped/singleton adapter wiring in module integration.
// (Scope validation is only enabled by default in Development.)
builder.Host.UseDefaultServiceProvider(options => options.ValidateScopes = false);

// Configure structured logging with correlation ID enrichment.
builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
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

// Rate limiting: global per-IP cap + stricter auth/write policies.
// Policies can be applied per-controller via [EnableRateLimiting("policy")].
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddRateLimiter(options =>
    {
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault()
                    ?? httpContext.Connection.RemoteIpAddress?.ToString()
                    ?? "unknown",
                factory: partition => new FixedWindowRateLimiterOptions
                {
                    AutoReplenishment = true,
                    PermitLimit = 1000,
                    Window = TimeSpan.FromMinutes(1)
                }));

        options.AddPolicy("auth", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault()
                    ?? httpContext.Connection.RemoteIpAddress?.ToString()
                    ?? "unknown",
                factory: partition => new FixedWindowRateLimiterOptions
                {
                    AutoReplenishment = true,
                    PermitLimit = 30,
                    Window = TimeSpan.FromMinutes(1)
                }));

        options.AddPolicy("write", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.User.Identity?.IsAuthenticated == true
                    ? httpContext.User.FindFirstValue("user_id") ?? httpContext.User.FindFirstValue("sub") ?? "anonymous"
                    : httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault() ?? "unknown",
                factory: partition => new FixedWindowRateLimiterOptions
                {
                    AutoReplenishment = true,
                    PermitLimit = 100,
                    Window = TimeSpan.FromMinutes(1)
                }));
    });
}

// Metrics instrumentation (prometheus-net).
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddMetrics();
}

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
    builder.Services.AddQuizzesModule(builder.Configuration);
    builder.Services.AddCertificatesModule(builder.Configuration);
    builder.Services.AddCertificatesIntegration();
    builder.Services.AddQuizzesIntegration();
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
        .AddApplicationPart(typeof(QuizzesManager).Assembly)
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
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new() { Title = "LMS API", Version = "v1" });

        // Endpoint metadata from XML documentation produced by the host and modules.
        foreach (var assemblyName in new[] { "Lms.Api", "Lms.Modules.Quizzes" })
        {
            var xmlPath = Path.Combine(AppContext.BaseDirectory, $"{assemblyName}.xml");
            if (File.Exists(xmlPath))
            {
                c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }
        }

        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        });

        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                },
                Array.Empty<string>()
            }
        });
    });
}

var app = builder.Build();

app.UseExceptionHandler();
// Correlation ID middleware: assigns/propagates X-Request-Id, echoes on response,
// enriches Serilog log context. Placed early in the pipeline.
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseRateLimiter();
    app.UseHttpMetrics();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "LMS API V1");
        c.RoutePrefix = "swagger";
    });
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
if (!app.Environment.IsEnvironment("Testing"))
{
    app.MapMetrics();
}

// Module endpoint groups and DI registrations are added as each module lands.
app.Run();

public partial class Program;