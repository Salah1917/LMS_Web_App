namespace Lms.Modules.Analytics;

/// <summary>
/// Public facade for the Analytics module. Other modules and <c>Lms.Api</c> depend on
/// this contract only; internal domain/application/infrastructure types stay
/// private. Implemented during the <c>feat(Analytics.ToLowerInvariant())</c> slice.
/// </summary>
public interface IAnalyticsApi
{
}