namespace Lms.Modules.Auth.Domain;

/// <summary>
/// LMS account roles. A user may hold multiple roles; instructor access is
/// granted only when an admin approves a pending instructor application.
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