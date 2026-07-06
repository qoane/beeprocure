using BeeProcure.Application.Abstractions;
using Microsoft.AspNetCore.Http;

namespace BeeProcure.Infrastructure.Identity;

/// <summary>
/// DEMO SHIM: identifies the actor from X-Demo-User / X-Demo-Role headers so
/// role-based behavior can be demonstrated without standing up an IdP.
/// Replace with OIDC (Entra ID / Keycloak) for SSO + MFA before production.
/// </summary>
public class HeaderCurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    public string UserName => http.HttpContext?.Request.Headers["X-Demo-User"].FirstOrDefault() ?? "anonymous";
    public string Role => http.HttpContext?.Request.Headers["X-Demo-Role"].FirstOrDefault() ?? "Guest";
}
