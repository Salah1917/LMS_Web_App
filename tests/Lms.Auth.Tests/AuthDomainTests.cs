using Lms.Modules.Auth.Domain;
using Lms.SharedKernel.Domain;

namespace Lms.Auth.Tests;

public sealed class AuthDomainTests
{
    [Fact]
    public void Register_adds_student_role_and_normalizes_email()
    {
        var now = DateTimeOffset.UtcNow;

        var user = AuthUser.Register(
            "  Student@Example.COM ",
            " Student ",
            "password-hash",
            now,
            [UserRoles.Student]);

        Assert.Equal("student@example.com", user.Email);
        Assert.Equal("Student", user.FullName);
        Assert.Equal(new[] { "student" }, user.GetRoleNames());
        Assert.Equal(UserStatus.Pending, user.Status);
        Assert.True(user.HasRole(UserRoles.Student));
        Assert.False(user.HasRole(UserRoles.Instructor));
    }

    [Fact]
    public void Add_role_is_idempotent_and_preserves_existing_roles()
    {
        var user = AuthUser.Register(
            "instructor@example.com",
            "Instructor",
            "password-hash",
            DateTimeOffset.UtcNow,
            [UserRoles.Student]);

        user.AddRole(UserRoles.Instructor);
        user.AddRole(UserRoles.Instructor);
        user.AddRole(UserRoles.Admin);

        Assert.Equal(
            new[] { "student", "instructor", "admin" },
            user.GetRoleNames());
    }

    [Fact]
    public void Failed_login_locks_the_account_after_max_attempts()
    {
        var user = AuthUser.Register(
            "lock@example.com",
            "Lock",
            "password-hash",
            DateTimeOffset.UtcNow,
            [UserRoles.Student]);

        var now = DateTimeOffset.UtcNow;
        var lockout = TimeSpan.FromMinutes(15);

        Assert.False(user.RegisterFailedLogin(now, 5, lockout));
        Assert.False(user.RegisterFailedLogin(now.AddSeconds(1), 5, lockout));
        Assert.False(user.RegisterFailedLogin(now.AddSeconds(2), 5, lockout));
        Assert.False(user.RegisterFailedLogin(now.AddSeconds(3), 5, lockout));
        Assert.True(user.RegisterFailedLogin(now.AddSeconds(4), 5, lockout));

        Assert.True(user.IsLockedOut(now.AddSeconds(5)));
        Assert.Equal(0, user.FailedLoginAttempts);
        Assert.NotNull(user.LockoutUntil);
    }

    [Fact]
    public void Instructor_application_reject_requires_reason_and_approve_is_terminal()
    {
        var now = DateTimeOffset.UtcNow;
        var application = InstructorApplication.Request(Guid.NewGuid(), now);

        Assert.Equal(InstructorApplicationStatus.Pending, application.Status);

        Assert.Throws<ArgumentException>(() => application.Reject(Guid.NewGuid(), "   ", now));

        application.Reject(Guid.NewGuid(), "No teaching experience", now);
        Assert.Equal(InstructorApplicationStatus.Rejected, application.Status);
        Assert.Equal("No teaching experience", application.RejectionReason);
        Assert.Throws<DomainException>(() => application.Approve(Guid.NewGuid(), now));
    }
}