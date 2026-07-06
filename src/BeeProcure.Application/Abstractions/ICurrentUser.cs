namespace BeeProcure.Application.Abstractions;

/// <summary>
/// Who is acting. In the demo scaffold this is fed by headers; in production
/// it is backed by the authenticated principal (SSO/MFA via OIDC).
/// </summary>
public interface ICurrentUser
{
    string UserName { get; }
    string Role { get; }
}
