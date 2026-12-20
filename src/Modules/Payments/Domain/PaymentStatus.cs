namespace Lms.Modules.Payments.Domain;

/// <summary>Lifecycle state of a payment.</summary>
public enum PaymentStatus
{
    Pending,
    Succeeded,
    Failed,
    Refunded,
    PartiallyRefunded
}
