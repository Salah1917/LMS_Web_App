namespace Lms.Modules.Users.Domain;

/// <summary>
/// LMS role names. Roles are additive; an instructor is also a student.
/// </summary>
public static class UserRoles
{
    public const string Student = "student";
    public const string Instructor = "instructor";
    public const string Admin = "admin";

    public static bool IsValid(string role) =>
        role is Student or Instructor or Admin;

    public static IReadOnlyList<string> All { get; } = [Student, Instructor, Admin];
}