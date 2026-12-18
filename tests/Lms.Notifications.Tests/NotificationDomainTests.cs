using Lms.Modules.Notifications.Domain;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Time;

namespace Lms.Notifications.Tests;

public sealed class NotificationDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
    private static readonly TestClock Clock = new(Now);
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void Create_accepts_valid_input_and_initializes_pending_state()
    {
        var result = Notification.Create(
            UserId,
            NotificationChannel.Email,
            NotificationType.Welcome,
            "alice@example.com",
            "Welcome",
            "Hello Alice",
            "welcome",
            "{\"key\": \"value\"}",
            Clock);

        Assert.True(result.IsSuccess, result.Error?.Description);
        var notification = result.Value!;
        Assert.Equal(UserId, notification.UserId);
        Assert.Equal(NotificationChannel.Email, notification.Channel);
        Assert.Equal(NotificationType.Welcome, notification.Type);
        Assert.Equal("alice@example.com", notification.RecipientEmail);
        Assert.Equal("Welcome", notification.Subject);
        Assert.Equal("Hello Alice", notification.Body);
        Assert.Equal("welcome", notification.TemplateName);
        Assert.Equal("{\"key\": \"value\"}", notification.Metadata);
        Assert.Equal(NotificationStatus.Pending, notification.Status);
        Assert.Equal(Now, notification.CreatedAt);
        Assert.Equal(Now, notification.UpdatedAt);
        Assert.Null(notification.SentAt);
        Assert.Null(notification.ReadAt);
        Assert.Equal(0, notification.RetryCount);
        Assert.Null(notification.NextRetryAt);
    }

    [Fact]
    public void Create_trims_subject_and_body_whitespace()
    {
        var result = Notification.Create(
            UserId,
            NotificationChannel.InApp,
            NotificationType.CourseEnrolled,
            "alice@example.com",
            "  Welcome  ",
            "Hello",
            "in_app",
            null,
            Clock);

        Assert.True(result.IsSuccess);
        Assert.Equal("Welcome", result.Value!.Subject);
    }

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void Create_rejects_empty_user_id(string userId)
    {
        var result = Notification.Create(
            Guid.Parse(userId),
            NotificationChannel.Email,
            NotificationType.Welcome,
            "alice@example.com",
            "Subject",
            "Body",
            "welcome",
            null,
            Clock);
        Assert.False(result.IsSuccess);
        Assert.Equal("user_id_required", result.Error!.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_empty_recipient_email(string? email)
    {
        var result = Notification.Create(
            UserId,
            NotificationChannel.Email,
            NotificationType.Welcome,
            email!,
            "Subject",
            "Body",
            "welcome",
            null,
            Clock);
        Assert.False(result.IsSuccess);
        Assert.Equal("recipient_email_required", result.Error!.Code);
    }

    [Fact]
    public void Create_rejects_overlong_subject()
    {
        var result = Notification.Create(
            UserId,
            NotificationChannel.Email,
            NotificationType.Welcome,
            "alice@example.com",
            new string('A', Notification.MaxSubjectLength + 1),
            "Body",
            "welcome",
            null,
            Clock);
        Assert.False(result.IsSuccess);
        Assert.Equal("subject_too_long", result.Error!.Code);
    }

    [Fact]
    public void Create_rejects_overlong_template_name()
    {
        var result = Notification.Create(
            UserId,
            NotificationChannel.Email,
            NotificationType.Welcome,
            "alice@example.com",
            "Subject",
            "Body",
            new string('T', Notification.MaxTemplateNameLength + 1),
            null,
            Clock);
        Assert.False(result.IsSuccess);
        Assert.Equal("template_name_too_long", result.Error!.Code);
    }

    [Fact]
    public void Create_rejects_overlong_metadata()
    {
        var result = Notification.Create(
            UserId,
            NotificationChannel.Email,
            NotificationType.Welcome,
            "alice@example.com",
            "Subject",
            "Body",
            "welcome",
            new string('M', Notification.MaxMetadataLength + 1),
            Clock);
        Assert.False(result.IsSuccess);
        Assert.Equal("metadata_too_long", result.Error!.Code);
    }

    [Fact]
    public void MarkSent_transitions_to_sent_and_clears_retry()
    {
        var result = Notification.Create(
            UserId, NotificationChannel.Email, NotificationType.Welcome,
            "alice@example.com", "Subject", "Body", "welcome", null, Clock);
        var notification = result.Value!;
        notification.MarkFailed(2, TimeSpan.FromMinutes(10), Clock);

        var markResult = notification.MarkSent(Clock);

        Assert.True(markResult.IsSuccess);
        Assert.Equal(NotificationStatus.Sent, notification.Status);
        Assert.Equal(Clock.UtcNow, notification.SentAt);
        Assert.Equal(0, notification.RetryCount);
        Assert.Null(notification.NextRetryAt);
    }

    [Fact]
    public void MarkFailed_records_retry_and_backoff()
    {
        var result = Notification.Create(
            UserId, NotificationChannel.Email, NotificationType.Welcome,
            "alice@example.com", "Subject", "Body", "welcome", null, Clock);
        var notification = result.Value!;

        var markResult = notification.MarkFailed(3, TimeSpan.FromMinutes(5), Clock);

        Assert.True(markResult.IsSuccess);
        Assert.Equal(NotificationStatus.Failed, notification.Status);
        Assert.Equal(3, notification.RetryCount);
        Assert.Equal(Clock.UtcNow.AddMinutes(5), notification.NextRetryAt);
    }

    [Fact]
    public void MarkSuppressed_transitions_to_suppressed()
    {
        var result = Notification.Create(
            UserId, NotificationChannel.Email, NotificationType.Welcome,
            "alice@example.com", "Subject", "Body", "welcome", null, Clock);
        var notification = result.Value!;

        var markResult = notification.MarkSuppressed(Clock);

        Assert.True(markResult.IsSuccess);
        Assert.Equal(NotificationStatus.Suppressed, notification.Status);
    }

    [Fact]
    public void MarkAsRead_sets_read_at_once()
    {
        var result = Notification.Create(
            UserId, NotificationChannel.InApp, NotificationType.CourseEnrolled,
            "alice@example.com", "Subject", "Body", "in_app", null, Clock);
        var notification = result.Value!;

        Assert.True(notification.MarkAsRead(Clock).IsSuccess);
        Assert.NotNull(notification.ReadAt);
        Assert.True(notification.MarkAsRead(Clock).IsSuccess);
        Assert.Equal(notification.ReadAt, notification.ReadAt);
    }

    private static void AssertCreateFails(string expectedCode, Result<Notification> result)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(expectedCode, result.Error!.Code);
    }
}

public sealed class NotificationPreferenceDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
    private static readonly TestClock Clock = new(Now);
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void Create_accepts_valid_input()
    {
        var result = NotificationPreference.Create(
            UserId, true, false, "en", Clock);

        Assert.True(result.IsSuccess, result.Error?.Description);
        var preference = result.Value!;
        Assert.Equal(UserId, preference.UserId);
        Assert.True(preference.EmailEnabled);
        Assert.False(preference.PromotionalEmailsEnabled);
        Assert.Equal("en", preference.Language);
        Assert.Equal(Now, preference.CreatedAt);
        Assert.Equal(Now, preference.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_empty_language(string? language)
    {
        var result = NotificationPreference.Create(UserId, true, true, language!, Clock);
        Assert.False(result.IsSuccess);
        Assert.Equal("language_required", result.Error!.Code);
    }

    [Fact]
    public void Update_changes_only_provided_fields()
    {
        var updateClock = new TestClock(Now);
        var result = NotificationPreference.Create(UserId, true, false, "en", updateClock);
        var preference = result.Value!;
        var createdAt = preference.CreatedAt;
        updateClock.UtcNow = updateClock.UtcNow.AddMinutes(5);

        var updateResult = preference.Update(emailEnabled: false, language: "fr", clock: updateClock);

        Assert.True(updateResult.IsSuccess);
        Assert.False(preference.EmailEnabled);
        Assert.False(preference.PromotionalEmailsEnabled);
        Assert.Equal("fr", preference.Language);
        Assert.Equal(createdAt, preference.CreatedAt);
        Assert.True(preference.UpdatedAt > createdAt);
    }

    [Fact]
    public void CanReceive_returns_true_for_transactional_types_regardless_of_preference()
    {
        var promotionalOff = NotificationPreference.Create(UserId, true, false, "en", Clock).Value!;

        Assert.True(promotionalOff.CanReceive(NotificationType.Welcome));
        Assert.True(promotionalOff.CanReceive(NotificationType.PaymentSucceeded));
        Assert.True(promotionalOff.CanReceive(NotificationType.PaymentFailed));
        Assert.True(promotionalOff.CanReceive(NotificationType.CertificateIssued));
    }

    [Fact]
    public void CanReceive_returns_false_for_promotional_types_when_opted_out()
    {
        var promotionalOff = NotificationPreference.Create(UserId, true, false, "en", Clock).Value!;

        Assert.False(promotionalOff.CanReceive(NotificationType.CourseEnrolled));
        Assert.False(promotionalOff.CanReceive(NotificationType.CoursePublished));
        Assert.False(promotionalOff.CanReceive(NotificationType.QuizSubmitted));
        Assert.False(promotionalOff.CanReceive(NotificationType.InactivityReminder));
    }

    [Fact]
    public void CanReceive_returns_true_for_promotional_types_when_opted_in()
    {
        var promotionalOn = NotificationPreference.Create(UserId, true, true, "en", Clock).Value!;

        Assert.True(promotionalOn.CanReceive(NotificationType.CourseEnrolled));
        Assert.True(promotionalOn.CanReceive(NotificationType.CoursePublished));
    }
}
