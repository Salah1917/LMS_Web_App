using System.Net;
using System.Net.Http.Json;
using Lms.Modules.Notifications.Contracts;
using Lms.Modules.Notifications.Domain;
using Lms.SharedKernel.Events;

namespace Lms.Notifications.Tests;

public sealed class NotificationApiTests : NotificationsTestBase
{
    protected override NotificationsApiFactory Factory { get; } = new();

    private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task Get_notifications_returns_empty_list_with_zero_unread_count()
    {
        var response = await ClientFor(UserId).GetAsync("/api/notifications");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await ReadAsync<NotificationsListResponse>(response);
        Assert.Empty(list.Data);
        Assert.Equal(0, list.TotalCount);
        Assert.Equal(0, list.UnreadCount);
    }

    [Fact]
    public async Task Get_notifications_supports_pagination_and_unread_filter()
    {
        await Factory.PublishAsync(new UserRegistered(
            UserId, "alice@example.com", "Alice", "learner", Factory.Clock.UtcNow));
        await Factory.PublishAsync(new UserRegistered(
            OtherUserId, "bob@example.com", "Bob", "learner", Factory.Clock.UtcNow));

        var all = await ReadAsync<NotificationsListResponse>(
            await ClientFor(UserId).GetAsync("/api/notifications"));
        Assert.Single(all.Data);
        Assert.Equal(1, all.TotalCount);
        Assert.Equal(1, all.UnreadCount);

        var unread = await ReadAsync<NotificationsListResponse>(
            await ClientFor(UserId).GetAsync("/api/notifications?unread=true"));
        Assert.Single(unread.Data);
        Assert.Equal(1, unread.UnreadCount);

        var read = await ReadAsync<NotificationsListResponse>(
            await ClientFor(UserId).GetAsync("/api/notifications?unread=false"));
        Assert.Empty(read.Data);
    }

    [Fact]
    public async Task Get_notifications_excludes_other_users_notifications()
    {
        await Factory.PublishAsync(new UserRegistered(
            OtherUserId, "bob@example.com", "Bob", "learner", Factory.Clock.UtcNow));

        var response = await ClientFor(UserId).GetAsync("/api/notifications");
        var list = await ReadAsync<NotificationsListResponse>(response);
        Assert.Empty(list.Data);
        Assert.Equal(0, list.UnreadCount);
    }

    [Fact]
    public async Task Mark_as_read_returns_204_for_owner()
    {
        await Factory.PublishAsync(new UserRegistered(
            UserId, "alice@example.com", "Alice", "learner", Factory.Clock.UtcNow));
        var notification = (await Factory.GetNotificationsAsync(UserId)).First();

        var response = await ClientFor(UserId).PutAsync($"/api/notifications/{notification.Id}/read", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var found = await Factory.FindNotificationAsync(notification.Id);
        Assert.NotNull(found!.ReadAt);
    }

    [Fact]
    public async Task Mark_as_read_returns_404_when_not_found()
    {
        var response = await ClientFor(UserId).PutAsync($"/api/notifications/{Guid.NewGuid()}/read", null);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Mark_as_read_returns_403_for_another_users_notification()
    {
        await Factory.PublishAsync(new UserRegistered(
            OtherUserId, "bob@example.com", "Bob", "learner", Factory.Clock.UtcNow));
        var notification = (await Factory.GetNotificationsAsync(OtherUserId)).First();

        var response = await ClientFor(UserId).PutAsync($"/api/notifications/{notification.Id}/read", null);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Mark_all_as_read_marks_unread_and_returns_count()
    {
        await Factory.PublishAsync(new UserRegistered(
            UserId, "alice@example.com", "Alice", "learner", Factory.Clock.UtcNow));
        await Factory.PublishAsync(new UserRegistered(
            UserId, "alice@example.com", "Alice", "learner", Factory.Clock.UtcNow));

        var before = await ReadAsync<NotificationsListResponse>(
            await ClientFor(UserId).GetAsync("/api/notifications?unread=true"));
        Assert.Equal(2, before.UnreadCount);

        var response = await ClientFor(UserId).PutAsync("/api/notifications/read-all", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var count = await response.Content.ReadFromJsonAsync<int>();
        Assert.Equal(2, count);

        var after = await ReadAsync<NotificationsListResponse>(
            await ClientFor(UserId).GetAsync("/api/notifications?unread=true"));
        Assert.Equal(0, after.UnreadCount);
    }

    [Fact]
    public async Task Get_preferences_returns_404_when_not_configured()
    {
        var response = await ClientFor(UserId).GetAsync("/api/users/me/notification-settings");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Put_preferences_creates_and_returns_them()
    {
        var request = new UpdateNotificationPreferencesRequest(true, false, "fr");

        var response = await ClientFor(UserId).PutAsJsonAsync(
            "/api/users/me/notification-settings", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var prefs = await ReadAsync<NotificationPreferenceResponse>(response);
        Assert.True(prefs.EmailEnabled);
        Assert.False(prefs.PromotionalEmailsEnabled);
        Assert.Equal("fr", prefs.Language);
        Assert.Equal(UserId, prefs.UserId);
    }

    [Fact]
    public async Task Put_preferences_updates_existing_values()
    {
        await ClientFor(UserId).PutAsJsonAsync(
            "/api/users/me/notification-settings",
            new UpdateNotificationPreferencesRequest(true, false, "en"));

        var response = await ClientFor(UserId).PutAsJsonAsync(
            "/api/users/me/notification-settings",
            new UpdateNotificationPreferencesRequest(false, true, "de"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var prefs = await ReadAsync<NotificationPreferenceResponse>(response);
        Assert.False(prefs.EmailEnabled);
        Assert.True(prefs.PromotionalEmailsEnabled);
        Assert.Equal("de", prefs.Language);
    }

    [Fact]
    public async Task Put_preferences_returns_422_for_invalid_language()
    {
        var response = await ClientFor(UserId).PutAsJsonAsync(
            "/api/users/me/notification-settings",
            new UpdateNotificationPreferencesRequest(true, true, new string('x', 11)));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Endpoints_return_401_without_auth_header()
    {
        var client = Factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/notifications")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me/notification-settings")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsync("/api/notifications/read-all", null)).StatusCode);
    }
}
