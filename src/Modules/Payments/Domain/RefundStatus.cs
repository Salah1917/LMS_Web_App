namespace Lms.Modules.Payments.Domain;

/// <summary>Lifecycle state of a refund.</summary>
public enum RefundStatus
{
    Pending,
    Succeeded,
    Failed
}
