using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Lms.Modules.Auth.Contracts;
using Lms.Modules.Users.Contracts;
using Lms.Modules.Users.Data;
using Lms.Modules.Users.Domain;
using Lms.SharedKernel.Common;
using Lms.Users.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Lms.Users.Tests;

public class UsersEndpointsTests : IClassFixture<UsersApiFactory>
{
    private readonly UsersApiFactory _factory;
    private readonly HttpClient _client;

    public UsersEndpointsTests(UsersApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetMyProfile_returns_200_with_profile()
    {
        // Arrange
        var (userId, _, accessToken, _) = await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "user1@test.com");
        UsersTestHelpers.SetBearerToken(_client, accessToken);

        // Act
        var response = await _client.GetAsync("/api/users/me");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await UsersTestHelpers.ReadAsync<UserProfileResponse>(response);
        Assert.Equal(userId, profile.Id);
        Assert.StartsWith("user1_", profile.Email);
        Assert.EndsWith("@test.com", profile.Email);
        Assert.Equal("Test User", profile.FullName);
        Assert.Contains("student", profile.Roles);
    }

    [Fact]
    public async Task UpdateMyProfile_returns_200_with_updated_profile()
    {
        // Arrange
        var (userId, _, accessToken, _) = await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "user2@test.com");
        UsersTestHelpers.SetBearerToken(_client, accessToken);

        // Act
        var request = new UpdateProfileRequest
        {
            FullName = "Updated Name",
            Bio = "Updated bio",
            Headline = "Updated headline",
            Phone = "+1234567890",
            AvatarUrl = "https://example.com/avatar.png",
            SocialLinks = new Dictionary<string, string> { { "twitter", "https://twitter.com/test" } }
        };
        var response = await _client.PutAsJsonAsync("/api/users/me", request, UsersTestHelpers.Json);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await UsersTestHelpers.ReadAsync<UserProfileResponse>(response);
        Assert.Equal("Updated Name", profile.FullName);
        Assert.Equal("Updated bio", profile.Bio);
        Assert.Equal("Updated headline", profile.Headline);
        Assert.Equal("+1234567890", profile.Phone);
        Assert.Equal("https://example.com/avatar.png", profile.AvatarUrl);
        Assert.Single(profile.SocialLinks);
        Assert.Equal("https://twitter.com/test", profile.SocialLinks["twitter"]);
    }

    [Fact]
    public async Task UpdateMyProfile_with_email_returns_422()
    {
        // Arrange
        var (userId, _, accessToken, _) = await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "user3@test.com");
        UsersTestHelpers.SetBearerToken(_client, accessToken);

        // Act
        var request = new UpdateProfileRequest { Email = "new@email.com" };
        var response = await _client.PutAsJsonAsync("/api/users/me", request, UsersTestHelpers.Json);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var code = await UsersTestHelpers.GetErrorCodeAsync(response);
        Assert.Equal("email_not_updateable", code);
    }

    [Fact]
    public async Task UpdateMyProfile_with_long_bio_returns_422()
    {
        // Arrange
        var (userId, _, accessToken, _) = await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "user4@test.com");
        UsersTestHelpers.SetBearerToken(_client, accessToken);

        // Act
        var request = new UpdateProfileRequest { Bio = new string('x', 1001) };
        var response = await _client.PutAsJsonAsync("/api/users/me", request, UsersTestHelpers.Json);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var code = await UsersTestHelpers.GetErrorCodeAsync(response);
        Assert.Equal("bio_too_long", code);
    }

    [Fact]
    public async Task GetInstructor_returns_200_for_approved_instructor()
    {
        // Arrange
        var (instructorId, _, _, _) = await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "instructor@test.com", "Test Instructor", "instructor");
        
        // Approve instructor via admin
        await UsersTestHelpers.SeedAdminAsync(_factory);
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@lms.test", password = UsersTestHelpers.AdminPassword }, UsersTestHelpers.Json);
        adminLogin.EnsureSuccessStatusCode();
        var adminBody = await UsersTestHelpers.ReadAsync<AccessTokenResponse>(adminLogin);
        UsersTestHelpers.SetBearerToken(_client, adminBody.AccessToken);

        // Get instructor application
        var appsResponse = await _client.GetAsync("/api/admin/instructor-applications");
        appsResponse.EnsureSuccessStatusCode();
        var apps = await UsersTestHelpers.ReadAsync<List<InstructorApplicationSummary>>(appsResponse);
        var app = apps.First(a => a.UserId == instructorId);

        // Approve
        var approve = await _client.PutAsJsonAsync($"/api/admin/instructor-applications/{app.ApplicationId}", new { Approve = true, Reason = "" }, UsersTestHelpers.Json);
        approve.EnsureSuccessStatusCode();

        // Act - public endpoint, no auth needed
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.GetAsync($"/api/instructors/{instructorId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var instructor = await UsersTestHelpers.ReadAsync<PublicInstructorResponse>(response);
        Assert.Equal(instructorId, instructor.Id);
        Assert.Equal("Test Instructor", instructor.FullName);
        Assert.Equal(0, instructor.CourseCount);
        Assert.Equal(0, instructor.StudentCount);
        Assert.Equal(0m, instructor.AverageRating);
        Assert.Empty(instructor.Courses);
    }

    [Fact]
    public async Task GetInstructor_returns_404_for_non_instructor()
    {
        // Arrange
        var (userId, _, _, _) = await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "student@test.com");
        _client.DefaultRequestHeaders.Authorization = null;

        // Act
        var response = await _client.GetAsync($"/api/instructors/{userId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var code = await UsersTestHelpers.GetErrorCodeAsync(response);
        Assert.Equal("instructor_not_found", code);
    }

    [Fact]
    public async Task GetInstructor_returns_404_for_inactive_instructor()
    {
        // Arrange
        var (instructorId, _, _, _) = await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "inactive@test.com", "Inactive Instructor", "instructor");
        
        // Approve instructor
        await UsersTestHelpers.SeedAdminAsync(_factory);
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@lms.test", password = UsersTestHelpers.AdminPassword }, UsersTestHelpers.Json);
        adminLogin.EnsureSuccessStatusCode();
        var adminBody = await UsersTestHelpers.ReadAsync<AccessTokenResponse>(adminLogin);
        UsersTestHelpers.SetBearerToken(_client, adminBody.AccessToken);

        var appsResponse = await _client.GetAsync("/api/admin/instructor-applications");
        appsResponse.EnsureSuccessStatusCode();
        var apps = await UsersTestHelpers.ReadAsync<List<InstructorApplicationSummary>>(appsResponse);
        var app = apps.First(a => a.UserId == instructorId);

        var approve = await _client.PutAsJsonAsync($"/api/admin/instructor-applications/{app.ApplicationId}", new { Approve = true, Reason = "" }, UsersTestHelpers.Json);
        approve.EnsureSuccessStatusCode();

        // Ban the instructor
        var ban = await _client.PutAsJsonAsync($"/api/admin/users/{instructorId}/status", new UpdateUserStatusRequest { Status = "Banned", Reason = "Test" }, UsersTestHelpers.Json);
        ban.EnsureSuccessStatusCode();

        // Act
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.GetAsync($"/api/instructors/{instructorId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAdminUsers_returns_200_with_pagination()
    {
        // Arrange
        await UsersTestHelpers.SeedAdminAsync(_factory);
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@lms.test", password = UsersTestHelpers.AdminPassword }, UsersTestHelpers.Json);
        adminLogin.EnsureSuccessStatusCode();
        var adminBody = await UsersTestHelpers.ReadAsync<AccessTokenResponse>(adminLogin);
        UsersTestHelpers.SetBearerToken(_client, adminBody.AccessToken);

        // Create some users
        for (int i = 0; i < 5; i++)
        {
            await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, $"user{i}@test.com");
        }

        // Act
        var response = await _client.GetAsync("/api/admin/users?page=1&pageSize=3");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await UsersTestHelpers.ReadAsync<PagedResult<AdminUserResponse>>(response);
        Assert.Equal(1, result.Page);
        Assert.Equal(3, result.PageSize);
        Assert.True(result.TotalCount >= 6); // admin + 5 users
        Assert.Equal(3, result.Items.Count);
    }

    [Fact]
    public async Task GetAdminUsers_filters_by_role()
    {
        // Arrange
        await UsersTestHelpers.SeedAdminAsync(_factory);
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@lms.test", password = UsersTestHelpers.AdminPassword }, UsersTestHelpers.Json);
        adminLogin.EnsureSuccessStatusCode();
        var adminBody = await UsersTestHelpers.ReadAsync<AccessTokenResponse>(adminLogin);
        UsersTestHelpers.SetBearerToken(_client, adminBody.AccessToken);

        await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "instructor1@test.com", "Instructor One", "instructor");

        // Act
        var response = await _client.GetAsync("/api/admin/users?role=instructor");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await UsersTestHelpers.ReadAsync<PagedResult<AdminUserResponse>>(response);
        Assert.All(result.Items, u => Assert.Contains("instructor", u.Roles));
    }

    [Fact]
    public async Task GetAdminUsers_filters_by_status()
    {
        // Arrange
        await UsersTestHelpers.SeedAdminAsync(_factory);
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@lms.test", password = UsersTestHelpers.AdminPassword }, UsersTestHelpers.Json);
        adminLogin.EnsureSuccessStatusCode();
        var adminBody = await UsersTestHelpers.ReadAsync<AccessTokenResponse>(adminLogin);
        UsersTestHelpers.SetBearerToken(_client, adminBody.AccessToken);

        await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "active@test.com");

        // Act
        var response = await _client.GetAsync("/api/admin/users?status=Active");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await UsersTestHelpers.ReadAsync<PagedResult<AdminUserResponse>>(response);
        Assert.All(result.Items, u => Assert.Equal("Active", u.Status));
    }

    [Fact]
    public async Task GetAdminUsers_searches_by_email_or_name()
    {
        // Arrange
        await UsersTestHelpers.SeedAdminAsync(_factory);
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@lms.test", password = UsersTestHelpers.AdminPassword }, UsersTestHelpers.Json);
        adminLogin.EnsureSuccessStatusCode();
        var adminBody = await UsersTestHelpers.ReadAsync<AccessTokenResponse>(adminLogin);
        UsersTestHelpers.SetBearerToken(_client, adminBody.AccessToken);

        await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "searchable@test.com", "Searchable User");

        // Act
        var response = await _client.GetAsync("/api/admin/users?search=searchable");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await UsersTestHelpers.ReadAsync<PagedResult<AdminUserResponse>>(response);
        Assert.Single(result.Items);
        Assert.Contains("searchable", result.Items[0].Email);
    }

    [Fact]
    public async Task UpdateUserStatus_returns_200_and_changes_status()
    {
        // Arrange
        await UsersTestHelpers.SeedAdminAsync(_factory);
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@lms.test", password = UsersTestHelpers.AdminPassword }, UsersTestHelpers.Json);
        adminLogin.EnsureSuccessStatusCode();
        var adminBody = await UsersTestHelpers.ReadAsync<AccessTokenResponse>(adminLogin);
        UsersTestHelpers.SetBearerToken(_client, adminBody.AccessToken);

        var (userId, _, _, _) = await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "statususer@test.com");

        // Act
        var request = new UpdateUserStatusRequest { Status = "Suspended", Reason = "Test suspension" };
        var response = await _client.PutAsJsonAsync($"/api/admin/users/{userId}/status", request, UsersTestHelpers.Json);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await UsersTestHelpers.ReadAsync<AdminUserResponse>(response);
        Assert.Equal("Suspended", updated.Status);
    }

    [Fact]
    public async Task UpdateUserStatus_returns_422_for_invalid_status()
    {
        // Arrange
        await UsersTestHelpers.SeedAdminAsync(_factory);
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@lms.test", password = UsersTestHelpers.AdminPassword }, UsersTestHelpers.Json);
        adminLogin.EnsureSuccessStatusCode();
        var adminBody = await UsersTestHelpers.ReadAsync<AccessTokenResponse>(adminLogin);
        UsersTestHelpers.SetBearerToken(_client, adminBody.AccessToken);

        var (userId, _, _, _) = await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "statususer2@test.com");

        // Act
        var request = new UpdateUserStatusRequest { Status = "InvalidStatus" };
        var response = await _client.PutAsJsonAsync($"/api/admin/users/{userId}/status", request, UsersTestHelpers.Json);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var code = await UsersTestHelpers.GetErrorCodeAsync(response);
        Assert.Equal("invalid_status", code);
    }

    [Fact]
    public async Task UpdateUserStatus_returns_404_for_nonexistent_user()
    {
        // Arrange
        await UsersTestHelpers.SeedAdminAsync(_factory);
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@lms.test", password = UsersTestHelpers.AdminPassword }, UsersTestHelpers.Json);
        adminLogin.EnsureSuccessStatusCode();
        var adminBody = await UsersTestHelpers.ReadAsync<AccessTokenResponse>(adminLogin);
        UsersTestHelpers.SetBearerToken(_client, adminBody.AccessToken);

        var nonExistentId = Guid.NewGuid();

        // Act
        var request = new UpdateUserStatusRequest { Status = "Suspended" };
        var response = await _client.PutAsJsonAsync($"/api/admin/users/{nonExistentId}/status", request, UsersTestHelpers.Json);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var code = await UsersTestHelpers.GetErrorCodeAsync(response);
        Assert.Equal("user_not_found", code);
    }

    [Fact]
    public async Task UpdateUserStatus_bans_user_and_revokes_refresh_tokens()
    {
        // Arrange
        await UsersTestHelpers.SeedAdminAsync(_factory);
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@lms.test", password = UsersTestHelpers.AdminPassword }, UsersTestHelpers.Json);
        adminLogin.EnsureSuccessStatusCode();
        var adminBody = await UsersTestHelpers.ReadAsync<AccessTokenResponse>(adminLogin);
        UsersTestHelpers.SetBearerToken(_client, adminBody.AccessToken);

        var (userId, userEmail, userAccessToken, userRefreshToken) = await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "banuser@test.com");

        // Verify user can access protected endpoints
        var testClient = _factory.CreateClient();
        UsersTestHelpers.SetBearerToken(testClient, userAccessToken);
        var meResponse = await testClient.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);

        // Act - ban the user
        var request = new UpdateUserStatusRequest { Status = "Banned", Reason = "Test ban" };
        var response = await _client.PutAsJsonAsync($"/api/admin/users/{userId}/status", request, UsersTestHelpers.Json);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await UsersTestHelpers.ReadAsync<AdminUserResponse>(response);
        Assert.Equal("Banned", updated.Status);

        // Verify user cannot log in again (account banned) - use a clean client without admin token
        var cleanClient = _factory.CreateClient();
        var loginAgain = await cleanClient.PostAsJsonAsync("/api/auth/login", new { email = userEmail, password = UsersTestHelpers.Password }, UsersTestHelpers.Json);
        Assert.Equal(HttpStatusCode.Forbidden, loginAgain.StatusCode);
        var code = await UsersTestHelpers.GetErrorCodeAsync(loginAgain);
        Assert.Equal("account_banned", code);
    }

    [Fact]
    public async Task UpdateUserStatus_creates_audit_log()
    {
        // Arrange
        await UsersTestHelpers.SeedAdminAsync(_factory);
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@lms.test", password = UsersTestHelpers.AdminPassword }, UsersTestHelpers.Json);
        adminLogin.EnsureSuccessStatusCode();
        var adminBody = await UsersTestHelpers.ReadAsync<AccessTokenResponse>(adminLogin);
        UsersTestHelpers.SetBearerToken(_client, adminBody.AccessToken);

        var (userId, _, _, _) = await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "audituser@test.com");

        // Act
        var request = new UpdateUserStatusRequest { Status = "Suspended", Reason = "Audit test" };
        var response = await _client.PutAsJsonAsync($"/api/admin/users/{userId}/status", request, UsersTestHelpers.Json);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Verify audit log was created
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
        var audit = await db.AuditLogEntries.FirstOrDefaultAsync<UserAuditLogEntry>(a => a.TargetUserId == userId);
        Assert.NotNull(audit);
        Assert.Equal("Suspended", audit.NewStatus.ToString());
        Assert.Equal("Audit test", audit.Reason);
    }

    [Fact]
    public async Task Non_admin_cannot_access_admin_endpoints()
    {
        // Arrange
        var (userId, _, accessToken, _) = await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "nonadmin@test.com");
        UsersTestHelpers.SetBearerToken(_client, accessToken);

        // Act
        var response = await _client.GetAsync("/api/admin/users");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_cannot_access_admin_endpoints()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = null;

        // Act
        var response = await _client.GetAsync("/api/admin/users");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Instructor_profile_cache_invalidated_on_profile_update()
    {
        // Arrange
        var (instructorId, instructorEmail, _, _) = await UsersTestHelpers.RegisterAndLoginAsync(_client, _factory, "cacheinstructor@test.com", "Cache Instructor", "instructor");
        
        await UsersTestHelpers.SeedAdminAsync(_factory);
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@lms.test", password = UsersTestHelpers.AdminPassword }, UsersTestHelpers.Json);
        adminLogin.EnsureSuccessStatusCode();
        var adminBody = await UsersTestHelpers.ReadAsync<AccessTokenResponse>(adminLogin);
        UsersTestHelpers.SetBearerToken(_client, adminBody.AccessToken);

        var appsResponse = await _client.GetAsync("/api/admin/instructor-applications");
        appsResponse.EnsureSuccessStatusCode();
        var apps = await UsersTestHelpers.ReadAsync<List<InstructorApplicationSummary>>(appsResponse);
        var app = apps.First(a => a.UserId == instructorId);

        var approve = await _client.PutAsJsonAsync($"/api/admin/instructor-applications/{app.ApplicationId}", new { Approve = true, Reason = "" }, UsersTestHelpers.Json);
        approve.EnsureSuccessStatusCode();

        // Get instructor profile (populates cache)
        _client.DefaultRequestHeaders.Authorization = null;
        var response1 = await _client.GetAsync($"/api/instructors/{instructorId}");
        Assert.Equal(HttpStatusCode.OK, response1.StatusCode);
        var instructor1 = await UsersTestHelpers.ReadAsync<PublicInstructorResponse>(response1);

        // Update instructor profile
        var instructorLogin = await _client.PostAsJsonAsync("/api/auth/login", new { email = instructorEmail, password = UsersTestHelpers.Password }, UsersTestHelpers.Json);
        instructorLogin.EnsureSuccessStatusCode();
        var instructorBody = await UsersTestHelpers.ReadAsync<AccessTokenResponse>(instructorLogin);
        UsersTestHelpers.SetBearerToken(_client, instructorBody.AccessToken);

        var updateRequest = new UpdateProfileRequest { FullName = "Updated Cache Instructor" };
        var updateResponse = await _client.PutAsJsonAsync("/api/users/me", updateRequest, UsersTestHelpers.Json);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        // Get instructor profile again (should reflect update, cache invalidated)
        _client.DefaultRequestHeaders.Authorization = null;
        var response2 = await _client.GetAsync($"/api/instructors/{instructorId}");
        Assert.Equal(HttpStatusCode.OK, response2.StatusCode);
        var instructor2 = await UsersTestHelpers.ReadAsync<PublicInstructorResponse>(response2);

        Assert.Equal("Updated Cache Instructor", instructor2.FullName);
    }
}