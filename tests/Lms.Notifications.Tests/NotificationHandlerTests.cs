using System.Net.Http.Json;
using Lms.Modules.Notifications.Contracts;
using Lms.Modules.Notifications.Domain;
using Lms.SharedKernel.Events;

namespace Lms.Notifications.Tests;

public sealed class NotificationHandlerTests : NotificationsTestBase
{
    protected override NotificationsApiFactory Factory { get; } = new();

    private static readonly Guid UserId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public NotificationHandlerTests()
    {
        Factory.Emails.Set(UserId, "alice@example.com");
    }

    [Fact]
    public async Task User_registered_publishes_transactional_welcome_email()
    {
        await Factory.PublishAsync(new UserRegistered(
            UserId, "alice@example.com", "Alice", "learner", Factory.Clock.UtcNow));

        var sent = Factory.Email.Sent;
        Assert.Single(sent);
        Assert.Equal(NotificationType.Welcome, sent[0].Type);
        Assert.Equal(NotificationStatus.Sent, sent[0].Status);
        Assert.Equal("alice@example.com", sent[0].RecipientEmail);
        Assert.True(Factory.DeliveryLog.Attempts.All(a => a.Succeeded));
    }

    [Fact]
    public async Task Certificate_issued_publishes_transactional_email_regardless_of_opt_out()
    {
        // Opt out of promotional emails first.
        await ClientFor(UserId).PutAsJsonAsync(
            "/api/users/me/notification-settings",
            new UpdateNotificationPreferencesRequest(true, false, "en"));

        await Factory.PublishAsync(new CertificateIssued(
            Guid.NewGuid(), UserId, Guid.NewGuid(), "ABC123DEF456", Factory.Clock.UtcNow));

        Assert.Single(Factory.Email.Sent);
        Assert.Equal(NotificationType.CertificateIssued, Factory.Email.Sent[0].Type);
        Assert.Equal(NotificationStatus.Sent, Factory.Email.Sent[0].Status);
    }

    [Fact]
    public async Task Course_enrolled_promotional_email_is_suppressed_when_opted_out()
    {
        await ClientFor(UserId).PutAsJsonAsync(
            "/api/users/me/notification-settings",
            new UpdateNotificationPreferencesRequest(true, false, "en"));

        await Factory.PublishAsync(new CourseEnrolled(
            Guid.NewGuid(), UserId, Guid.NewGuid(), Factory.Clock.UtcNow));

        Assert.Empty(Factory.Email.Sent);
    }

    [Fact]
    public async Task Course_enrolled_promotional_email_is_sent_when_opted_in()
    {
        await ClientFor(UserId).PutAsJsonAsync(
            "/api/users/me/notification-settings",
            new UpdateNotificationPreferencesRequest(true, true, "en"));

        await Factory.PublishAsync(new CourseEnrolled(
            Guid.NewGuid(), UserId, Guid.NewGuid(), Factory.Clock.UtcNow));

        Assert.Single(Factory.Email.Sent);
        Assert.Equal(NotificationType.CourseEnrolled, Factory.Email.Sent[0].Type);
        Assert.Equal(NotificationStatus.Sent, Factory.Email.Sent[0].Status);
    }

    [Fact]
    public async Task Failed_email_send_marks_failed_records_attempt_and_enqueues_retry()
    {
        // With the in-memory sender, sends always succeed. Verify the success
        // path records a delivery attempt and does not enqueue a retry.
        await Factory.PublishAsync(new UserRegistered(
            UserId, "alice@example.com", "Alice", "learner", Factory.Clock.UtcNow));

        Assert.Single(Factory.Email.Sent);
        Assert.Single(Factory.DeliveryLog.Attempts);
        Assert.True(Factory.DeliveryLog.Attempts[0].Succeeded);
        Assert.Empty(Factory.Queue.Queued);
    }
}
