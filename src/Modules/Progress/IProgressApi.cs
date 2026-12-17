namespace Lms.Modules.Progress;

/// <summary>
/// Public facade for the Progress module. Other modules and <c>Lms.Api</c> depend on
/// this contract only; internal domain/application/infrastructure types stay
/// private. Implemented during the <c>feat(Progress.ToLowerInvariant())</c> slice.
/// </summary>
public interface IProgressApi
{
}