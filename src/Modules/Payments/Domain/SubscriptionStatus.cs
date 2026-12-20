namespace Lms.Modules.Payments.Domain;

/// <summary>Lifecycle state of a subscription.</summary>
public enum SubscriptionStatus
{
    Incomplete,
    Active,
    PastDue,
    Canceled,
    IncompleteExpired
}
