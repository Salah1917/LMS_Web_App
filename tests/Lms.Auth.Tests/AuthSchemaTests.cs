using Lms.Modules.Auth.Data;
using Lms.Modules.Auth.Domain;
using Lms.Modules.Auth.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lms.Auth.Tests;

public sealed class AuthSchemaTests
{
    private static AuthDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AuthDbContext>()
            .UseSqlServer("Server=localhost;Database=LmsDesign;TrustServerCertificate=True;")
            .Options);

    [Fact]
    public void Model_uses_the_auth_schema_and_expected_tables()
    {
        using var db = CreateContext();
        var model = db.Model;

        Assert.Equal("auth", model.GetDefaultSchema());
        Assert.All(model.GetEntityTypes(), entity => Assert.Equal("auth", entity.GetSchema()));

        Assert.Equal("users", model.FindEntityType(typeof(AuthUser))!.GetTableName());
        Assert.Equal("user_roles", model.FindEntityType(typeof(AuthUserRole))!.GetTableName());
        Assert.Equal("instructor_applications", model.FindEntityType(typeof(InstructorApplication))!.GetTableName());
        Assert.Equal("refresh_tokens", model.FindEntityType(typeof(RefreshToken))!.GetTableName());
        Assert.Equal("otp_codes", model.FindEntityType(typeof(OtpCode))!.GetTableName());
        Assert.Equal("password_reset_tokens", model.FindEntityType(typeof(PasswordResetToken))!.GetTableName());
        Assert.Equal("login_attempts", model.FindEntityType(typeof(LoginAttempt))!.GetTableName());
    }

    [Fact]
    public void User_email_and_instructor_application_user_are_unique()
    {
        using var db = CreateContext();
        var model = db.Model;

        var userIndexes = model.FindEntityType(typeof(AuthUser))!.GetIndexes();
        Assert.Contains(userIndexes, index =>
            index.IsUnique && index.Properties.Select(property => property.Name).Contains(nameof(AuthUser.Email)));

        var applicationIndexes = model.FindEntityType(typeof(InstructorApplication))!.GetIndexes();
        Assert.Contains(applicationIndexes, index =>
            index.IsUnique && index.Properties.Any(property => property.Name == nameof(InstructorApplication.UserId)));
    }

    [Fact]
    public void Refresh_token_hash_is_unique()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(RefreshToken))!;

        Assert.Contains(entity.GetIndexes(), index =>
            index.IsUnique && index.Properties.Select(property => property.Name).Contains(nameof(RefreshToken.TokenHash)));
    }
}