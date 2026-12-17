namespace Lms.Modules.Enrollment.Domain;

/// <summary>Domain representation of the configurable refund rules.</summary>
public sealed record RefundPolicy(int WindowDays, decimal MaxProgressPercent);
