namespace Lms.Modules.Payments;

/// <summary>
/// Public facade for the Payments module. Other modules and <c>Lms.Api</c> depend on
/// this contract only; internal domain/application/infrastructure types stay
/// private. Implemented during the <c>feat(Payments.ToLowerInvariant())</c> slice.
/// </summary>
public interface IPaymentsApi
{
}