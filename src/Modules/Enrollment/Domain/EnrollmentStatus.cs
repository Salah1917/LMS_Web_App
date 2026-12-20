namespace Lms.Modules.Enrollment.Domain;

/// <summary>Lifecycle state of an enrollment. Active and Completed both grant access.</summary>
public enum EnrollmentStatus
{
    Active,
    Completed,
    Revoked
}
