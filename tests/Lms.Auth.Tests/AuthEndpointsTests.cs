using Lms.Auth.Tests.Infrastructure;
using Lms.Modules.Auth.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Lms.Auth.Tests;

public sealed class AuthEndpointsTests
{
    private const string StudentEmail = "student@example.com";
    private const string InstructorEmail = "instructor@example.com";
    private const string Password = "Passw0rd!";

    private static AuthApiFactory CreateFactory() => new();

    private static HttpClient CreateClient(AuthApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    private static HttpClient CreateCookielessClient(AuthApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    [Fact]
    public async Task Register_student_returns_201_and_otp_verification_enables_login()
    {
        using var factory = CreateFactory();
        var client = CreateClient(factory);

        var register = await AuthTestHelpers.RegisterAsync(client, StudentEmail, Password, "student");
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var registered = await register.Content.ReadFromJsonAsync<RegisterResponse>(AuthTestHelpers.Json);
        Assert.NotNull(registered);
        Assert.Equal("pending", registered!.Status);
        Assert.Equal(new[] { "student" }, registered.Roles);
        Assert.True(registered.RequiresOtp);
        Assert.Null(registered.InstructorApplicationId);

        var otp = factory.Otps.LatestFor(StudentEmail);
        Assert.False(string.IsNullOrWhiteSpace(otp));

        var verify = await client.PostAsJsonAsync(
            "/api/auth/verify-otp",
            new { email = StudentEmail, otpCode = otp },
            AuthTestHelpers.Json);
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);

        var login = await AuthTestHelpers.LoginAsync(client, StudentEmail, Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var loginBody = await login.Content.ReadFromJsonAsync<AccessTokenResponse>(AuthTestHelpers.Json);
        Assert.NotNull(loginBody!.User);
        Assert.Equal("active", loginBody.User.Status);
        Assert.Equal(new[] { "student" }, loginBody.User.Roles);
        Assert.False(string.IsNullOrEmpty(loginBody.AccessToken));
    }

    [Fact]
    public async Task Register_instructor_creates_pending_application_but_keeps_student_role()
    {
        using var factory = CreateFactory();
        var client = CreateClient(factory);

        var register = await AuthTestHelpers.RegisterAsync(client, InstructorEmail, Password, "instructor");
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var registered = await register.Content.ReadFromJsonAsync<RegisterResponse>(AuthTestHelpers.Json);
        Assert.NotNull(registered);
        Assert.Equal("pending", registered!.Status);
        Assert.Equal(new[] { "student" }, registered.Roles);
        Assert.NotNull(registered.InstructorApplicationId);
    }

    [Fact]
    public async Task Register_admin_returns_422()
    {
        using var factory = CreateFactory();
        var client = CreateClient(factory);

        var response = await AuthTestHelpers.RegisterAsync(
            client,
            "admin-self@example.com",
            Password,
            "admin");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("admin_role_not_allowed", await AuthTestHelpers.GetErrorCodeAsync(response));
    }

    [Fact]
    public async Task Register_duplicate_email_returns_409()
    {
        using var factory = CreateFactory();
        var client = CreateClient(factory);

        var first = await AuthTestHelpers.RegisterAsync(client, StudentEmail, Password, "student");
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var duplicate = await AuthTestHelpers.RegisterAsync(client, StudentEmail, "OtherPass123!", "student");
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("email_in_use", await AuthTestHelpers.GetErrorCodeAsync(duplicate));
    }

    [Fact]
    public async Task Login_pending_returns_403_and_otp_activation_allows_login()
    {
        using var factory = CreateFactory();
        var client = CreateClient(factory);

        var register = await AuthTestHelpers.RegisterAsync(client, StudentEmail, Password, "student");
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var pendingLogin = await AuthTestHelpers.LoginAsync(client, StudentEmail, Password);
        Assert.Equal(HttpStatusCode.Forbidden, pendingLogin.StatusCode);
        Assert.Equal("email_not_verified", await AuthTestHelpers.GetErrorCodeAsync(pendingLogin));

        var otp = factory.Otps.LatestFor(StudentEmail);
        var verify = await client.PostAsJsonAsync(
            "/api/auth/verify-otp",
            new { email = StudentEmail, otpCode = otp },
            AuthTestHelpers.Json);
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);

        var activeLogin = await AuthTestHelpers.LoginAsync(client, StudentEmail, Password);
        Assert.Equal(HttpStatusCode.OK, activeLogin.StatusCode);
    }

    [Fact]
    public async Task Refresh_rotates_tokens_and_reuse_revokes_every_active_token()
    {
        using var factory = CreateFactory();
        var client = CreateClient(factory);

        await AuthTestHelpers.RegisterAndVerifyAsync(client, factory, StudentEmail, Password);
        var login = await AuthTestHelpers.LoginAsync(client, StudentEmail, Password);
        var oldRefreshToken = AuthTestHelpers.GetRefreshToken(login);
        Assert.False(string.IsNullOrWhiteSpace(oldRefreshToken));

        var firstRefresh = await client.PostAsync("/api/auth/refresh", null);
        Assert.Equal(HttpStatusCode.OK, firstRefresh.StatusCode);
        var newRefreshToken = AuthTestHelpers.GetRefreshToken(firstRefresh);
        Assert.False(string.IsNullOrWhiteSpace(newRefreshToken));
        Assert.NotEqual(oldRefreshToken, newRefreshToken);

        var reuseClient = CreateCookielessClient(factory);
        var reuseRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        reuseRequest.Headers.Add("Cookie", $"refresh_token={oldRefreshToken}");
        var reuse = await reuseClient.SendAsync(reuseRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal("refresh_token_reused", await AuthTestHelpers.GetErrorCodeAsync(reuse));

        var afterReuseClient = CreateCookielessClient(factory);
        var afterReuseRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        afterReuseRequest.Headers.Add("Cookie", $"refresh_token={newRefreshToken}");
        var afterReuse = await afterReuseClient.SendAsync(afterReuseRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
    }

    [Fact]
    public async Task Admin_can_approve_instructor_and_revoke_existing_refresh_tokens()
    {
        using var factory = CreateFactory();
        await AuthTestHelpers.SeedAdminAsync(factory);

        var adminClient = CreateClient(factory);
        await AuthTestHelpers.LoginAndAuthenticateAsync(adminClient, AuthTestHelpers.AdminEmail, AuthTestHelpers.AdminPassword);

        var instructorClient = CreateClient(factory);
        await AuthTestHelpers.RegisterAndVerifyAsync(instructorClient, factory, InstructorEmail, Password, "instructor");
        var instructorLogin = await AuthTestHelpers.LoginAsync(instructorClient, InstructorEmail, Password);
        Assert.Equal(HttpStatusCode.OK, instructorLogin.StatusCode);

        var beforeApproval = await instructorLogin.Content.ReadFromJsonAsync<AccessTokenResponse>(AuthTestHelpers.Json);
        Assert.NotNull(beforeApproval!.User);
        Assert.Equal(new[] { "student" }, beforeApproval.User.Roles);

        var oldRefreshToken = AuthTestHelpers.GetRefreshToken(instructorLogin);
        Assert.False(string.IsNullOrWhiteSpace(oldRefreshToken));

        var listResponse = await adminClient.GetAsync("/api/admin/instructor-applications");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var applications = await listResponse.Content.ReadFromJsonAsync<List<InstructorApplicationSummary>>(AuthTestHelpers.Json);
        var application = applications!.Single(candidate => candidate.UserEmail == InstructorEmail);

        var approveResponse = await adminClient.PutAsJsonAsync(
            $"/api/admin/instructor-applications/{application.ApplicationId}",
            new { approve = true, reason = (string?)null },
            AuthTestHelpers.Json);
        Assert.Equal(HttpStatusCode.OK, approveResponse.StatusCode);

        var decided = await approveResponse.Content.ReadFromJsonAsync<DecideInstructorApplicationResponse>(AuthTestHelpers.Json);
        Assert.NotNull(decided);
        Assert.Equal("approved", decided!.Application.Status);
        Assert.True(decided.RevokedRefreshTokenCount >= 1);

        var replayClient = CreateCookielessClient(factory);
        var replayRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        replayRequest.Headers.Add("Cookie", $"refresh_token={oldRefreshToken}");
        var replay = await replayClient.SendAsync(replayRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        var newInstructorLogin = await AuthTestHelpers.LoginAsync(instructorClient, InstructorEmail, Password);
        Assert.Equal(HttpStatusCode.OK, newInstructorLogin.StatusCode);
        var afterApproval = await newInstructorLogin.Content.ReadFromJsonAsync<AccessTokenResponse>(AuthTestHelpers.Json);
        Assert.NotNull(afterApproval!.User);
        Assert.Contains("instructor", afterApproval.User.Roles);
        Assert.Contains("student", afterApproval.User.Roles);
    }

    [Fact]
    public async Task Admin_reject_requires_reason_and_leaves_student_role()
    {
        using var factory = CreateFactory();
        await AuthTestHelpers.SeedAdminAsync(factory);

        var adminClient = CreateClient(factory);
        await AuthTestHelpers.LoginAndAuthenticateAsync(adminClient, AuthTestHelpers.AdminEmail, AuthTestHelpers.AdminPassword);

        var instructorClient = CreateClient(factory);
        await AuthTestHelpers.RegisterAndVerifyAsync(instructorClient, factory, InstructorEmail, Password, "instructor");
        var login = await AuthTestHelpers.LoginAsync(instructorClient, InstructorEmail, Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var applications = await (await adminClient.GetAsync("/api/admin/instructor-applications"))
            .Content.ReadFromJsonAsync<List<InstructorApplicationSummary>>(AuthTestHelpers.Json);
        var application = applications!.Single(candidate => candidate.UserEmail == InstructorEmail);

        var missingReason = await adminClient.PutAsJsonAsync(
            $"/api/admin/instructor-applications/{application.ApplicationId}",
            new { approve = false, reason = (string?)null },
            AuthTestHelpers.Json);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, missingReason.StatusCode);
        Assert.Equal("reason_required", await AuthTestHelpers.GetErrorCodeAsync(missingReason));

        var reject = await adminClient.PutAsJsonAsync(
            $"/api/admin/instructor-applications/{application.ApplicationId}",
            new { approve = false, reason = "No teaching experience" },
            AuthTestHelpers.Json);
        Assert.Equal(HttpStatusCode.OK, reject.StatusCode);

        var decided = await reject.Content.ReadFromJsonAsync<DecideInstructorApplicationResponse>(AuthTestHelpers.Json);
        Assert.NotNull(decided);
        Assert.Equal("rejected", decided!.Application.Status);
        Assert.Equal("No teaching experience", decided.Application.RejectionReason);

        var instructorLogin = await AuthTestHelpers.LoginAsync(instructorClient, InstructorEmail, Password);
        Assert.Equal(HttpStatusCode.OK, instructorLogin.StatusCode);
        var body = await instructorLogin.Content.ReadFromJsonAsync<AccessTokenResponse>(AuthTestHelpers.Json);
        Assert.NotNull(body!.User);
        Assert.Equal(new[] { "student" }, body.User.Roles);
    }

    [Fact]
    public async Task Non_admin_gets_403_and_anonymous_gets_401_on_admin_endpoints()
    {
        using var factory = CreateFactory();
        var client = CreateClient(factory);

        await AuthTestHelpers.RegisterAndVerifyAsync(client, factory, StudentEmail, Password, "student");
        await AuthTestHelpers.LoginAndAuthenticateAsync(client, StudentEmail, Password);

        var forbidden = await client.GetAsync("/api/admin/instructor-applications");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var anonymous = await CreateCookielessClient(factory).GetAsync("/api/admin/instructor-applications");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task Reset_password_revokes_refresh_tokens_and_new_password_works()
    {
        using var factory = CreateFactory();
        var client = CreateClient(factory);

        await AuthTestHelpers.RegisterAndVerifyAsync(client, factory, StudentEmail, Password);
        var login = await AuthTestHelpers.LoginAsync(client, StudentEmail, Password);
        var oldRefreshToken = AuthTestHelpers.GetRefreshToken(login);
        Assert.False(string.IsNullOrWhiteSpace(oldRefreshToken));

        var forgot = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = StudentEmail }, AuthTestHelpers.Json);
        Assert.Equal(HttpStatusCode.OK, forgot.StatusCode);

        var resetToken = factory.ResetTokens.LatestFor(StudentEmail);
        var reset = await client.PostAsJsonAsync(
            "/api/auth/reset-password",
            new { token = resetToken, newPassword = "NewPassw0rd!" },
            AuthTestHelpers.Json);
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        var replayClient = CreateCookielessClient(factory);
        var replayRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        replayRequest.Headers.Add("Cookie", $"refresh_token={oldRefreshToken}");
        var replay = await replayClient.SendAsync(replayRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        var oldPasswordLogin = await AuthTestHelpers.LoginAsync(client, StudentEmail, Password);
        Assert.Equal(HttpStatusCode.Unauthorized, oldPasswordLogin.StatusCode);

        var newPasswordLogin = await AuthTestHelpers.LoginAsync(client, StudentEmail, "NewPassw0rd!");
        Assert.Equal(HttpStatusCode.OK, newPasswordLogin.StatusCode);
    }

    [Fact]
    public async Task Otp_verification_locks_after_five_wrong_attempts()
    {
        using var factory = CreateFactory();
        var client = CreateClient(factory);

        var register = await AuthTestHelpers.RegisterAsync(client, StudentEmail, Password, "student");
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var realOtp = factory.Otps.LatestFor(StudentEmail);
        var wrongOtp = realOtp == "000000" ? "111111" : "000000";

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/auth/verify-otp",
                new { email = StudentEmail, otpCode = wrongOtp },
                AuthTestHelpers.Json);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var locked = await client.PostAsJsonAsync(
            "/api/auth/verify-otp",
            new { email = StudentEmail, otpCode = wrongOtp },
            AuthTestHelpers.Json);
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
        Assert.Equal("too_many_otp_attempts", await AuthTestHelpers.GetErrorCodeAsync(locked));
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        using var factory = CreateFactory();
        var client = CreateClient(factory);

        await AuthTestHelpers.RegisterAndVerifyAsync(client, factory, StudentEmail, Password);
        var login = await AuthTestHelpers.LoginAsync(client, StudentEmail, Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var refreshToken = AuthTestHelpers.GetRefreshToken(login);
        Assert.False(string.IsNullOrWhiteSpace(refreshToken));

        var logout = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);

        var replayClient = CreateCookielessClient(factory);
        var replayRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        replayRequest.Headers.Add("Cookie", $"refresh_token={refreshToken}");
        var replay = await replayClient.SendAsync(replayRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
    }

    [Fact]
    public async Task Login_locks_account_after_five_failed_attempts()
    {
        using var factory = CreateFactory();
        var client = CreateClient(factory);

        await AuthTestHelpers.RegisterAndVerifyAsync(client, factory, StudentEmail, Password);

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            var response = await AuthTestHelpers.LoginAsync(client, StudentEmail, "WrongPass123!");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("invalid_credentials", await AuthTestHelpers.GetErrorCodeAsync(response));
        }

        var locked = await AuthTestHelpers.LoginAsync(client, StudentEmail, "WrongPass123!");
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
        Assert.Equal("account_locked", await AuthTestHelpers.GetErrorCodeAsync(locked));

        var correctPassword = await AuthTestHelpers.LoginAsync(client, StudentEmail, Password);
        Assert.Equal(HttpStatusCode.TooManyRequests, correctPassword.StatusCode);
        Assert.Equal("account_locked", await AuthTestHelpers.GetErrorCodeAsync(correctPassword));
    }
}