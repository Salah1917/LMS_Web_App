namespace Lms.Modules.Auth.Domain;

/// <summary>
/// Instructor application lifecycle. Only admins move an application out of
/// <see cref="Pending"/>.
/// </summary>
public enum InstructorApplicationStatus
{
    Pending,
    Approved,
    Rejected
}