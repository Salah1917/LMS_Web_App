namespace Lms.Modules.Auth;

/// <summary>
/// Public facade for the Auth module. Other modules and <c>Lms.Api</c> depend on
/// this contract only; internal domain/application/infrastructure types stay
/// private. Implemented during the <c>feat(Auth.ToLowerInvariant())</c> slice.
/// </summary>
public interface IAuthApi
{
}