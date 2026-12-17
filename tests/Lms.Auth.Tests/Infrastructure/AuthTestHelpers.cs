using System.Net.Http.Json;
using System.Text.Json;
using Lms.Modules.Auth.Contracts;
using Lms.Modules.Auth.Data;
using Lms.Modules.Auth.Domain;
using Lms.Modules.Auth.Security;
using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;

namespace Lms.Auth.Tests.Infrastructure;

public static class AuthTestHelpers
{
    public const string AdminEmail = "admin@lms.test";
    public const string AdminPassword = "AdminPass123!";
    public const string Password = "Passw0rd!";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task SeedAdminAsync(AuthApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var now = DateTimeOffset.UtcNow;
        var admin = AuthUser.Register(
            AdminEmail,
            "LMS Admin",
            PasswordHasher.Hash(AdminPassword),
            now,
            [UserRoles.Admin]);
        admin.VerifyEmail(now);
        db.AuthUsers.Add(admin);
        await db.SaveChangesAsync();
    }

    public static Task<HttpResponseMessage> RegisterAsync(
        HttpClient client,
        string email,
        string password,
        string role,
        string fullName = "Test User") =>
        client.PostAsJsonAsync(
            "/api/auth/register",
            new { email, fullName, password, role },
            Json);

    public static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password }, Json);

    public static async Task<AccessTokenResponse> LoginAndAuthenticateAsync(
        HttpClient client,
        string email,
        string password)
    {
        var response = await LoginAsync(client, email, password);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<AccessTokenResponse>(Json)
            ?? throw new InvalidOperationException("Login response did not contain an access token.");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return body;
    }

    public static async Task<string> RegisterAndVerifyAsync(
        HttpClient client,
        AuthApiFactory factory,
        string email,
        string password,
        string role = "student")
    {
        var register = await RegisterAsync(client, email, password, role);
        register.EnsureSuccessStatusCode();

        var otp = factory.Otps.LatestFor(email);
        var verify = await client.PostAsJsonAsync("/api/auth/verify-otp", new { email, otpCode = otp }, Json);
        verify.EnsureSuccessStatusCode();
        return otp;
    }

    public static string? GetRefreshToken(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
        {
            return null;
        }

        const string prefix = "refresh_token=";
        foreach (var value in values)
        {
            if (value.StartsWith(prefix, StringComparison.Ordinal))
            {
                return value[prefix.Length..].Split(';', 2)[0];
            }
        }

        return null;
    }

    public static async Task<string> GetErrorCodeAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        return document.RootElement.TryGetProperty("code", out var code)
            ? code.GetString() ?? string.Empty
            : string.Empty;
    }

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(Json)
            ?? throw new InvalidOperationException("Response did not contain a serializable payload.");
    }
}