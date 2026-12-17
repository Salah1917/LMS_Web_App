using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using Lms.Modules.Auth.Contracts;
using Lms.Modules.Auth.Data;
using Lms.Modules.Auth.Domain;
using Lms.Modules.Auth.Security;
using Lms.Modules.Users.Contracts;
using Lms.Modules.Users.Data;
using Lms.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lms.Users.Tests.Infrastructure;

public static class UsersTestHelpers
{
    public const string Password = "Passw0rd!";
    public const string AdminPassword = "AdminPass123!";
    public const string AdminEmail = "admin@lms.test";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task SeedAdminAsync(UsersApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var now = DateTimeOffset.UtcNow;
        
        var existingAdmin = await db.AuthUsers.FirstOrDefaultAsync(u => u.Email == AdminEmail);
        if (existingAdmin is not null)
        {
            // Ensure email is verified
            if (existingAdmin.Status == UserStatus.Pending)
            {
                existingAdmin.VerifyEmail(now);
                await db.SaveChangesAsync();
            }
            return;
        }
        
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

    private static int _userCounter = 0;

    public static async Task<(Guid UserId, string Email, string AccessToken, string? RefreshToken)> RegisterAndLoginAsync(
        HttpClient client,
        UsersApiFactory factory,
        string email,
        string fullName = "Test User",
        string role = "student")
    {
        // Make email unique to avoid conflicts in shared database
        var uniqueEmail = $"{email.Split('@')[0]}_{Interlocked.Increment(ref _userCounter)}@{email.Split('@')[1]}";
        
        var register = await client.PostAsJsonAsync("/api/auth/register", new { email = uniqueEmail, fullName, password = Password, role }, Json);
        register.EnsureSuccessStatusCode();

        var otp = factory.Otps.LatestFor(uniqueEmail);
        var verify = await client.PostAsJsonAsync("/api/auth/verify-otp", new { email = uniqueEmail, otpCode = otp }, Json);
        verify.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = uniqueEmail, password = Password }, Json);
        login.EnsureSuccessStatusCode();

        var loginBody = await login.Content.ReadFromJsonAsync<AccessTokenResponse>(Json)
            ?? throw new InvalidOperationException("Login response did not contain an access token.");

        var userId = loginBody.User?.UserId ?? throw new InvalidOperationException("Login response did not contain user info.");
        var refreshToken = GetRefreshToken(login);

        return (userId, uniqueEmail, loginBody.AccessToken, refreshToken);
    }

    public static void SetBearerToken(HttpClient client, string accessToken)
    {
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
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

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(Json)
            ?? throw new InvalidOperationException("Response did not contain a serializable payload.");
    }

    public static async Task<string> GetErrorCodeAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        return document.RootElement.TryGetProperty("code", out var code)
            ? code.GetString() ?? string.Empty
            : string.Empty;
    }
}