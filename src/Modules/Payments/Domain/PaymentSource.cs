namespace Lms.Modules.Payments.Domain;

/// <summary>How a payment was initiated.</summary>
public enum PaymentSource
{
    Checkout,
    Subscription,
    Coupon
}
