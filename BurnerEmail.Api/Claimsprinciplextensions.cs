using System.Security.Claims;
using BurnerEmail.Domain.Enums;

namespace BurnerEmail.Api;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? throw new InvalidOperationException("User ID claim is missing from token.");

        return Guid.Parse(value);
    }

    public static string GetEmail(this ClaimsPrincipal principal)
        => principal.FindFirstValue(ClaimTypes.Email)
           ?? throw new InvalidOperationException("Email claim is missing from token.");

    public static PlanTier GetPlanTier(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue("plan") ?? "free";
        return Enum.TryParse<PlanTier>(value, ignoreCase: true, out var tier)
            ? tier
            : PlanTier.Free;
    }

    public static string GetJti(this ClaimsPrincipal principal)
        => principal.FindFirstValue("jti")
           ?? throw new InvalidOperationException("JTI claim is missing from token.");

    public static bool IsMfaVerified(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue("mfa_verified");
        return bool.TryParse(value, out var result) && result;
    }

    public static bool HasScope(this ClaimsPrincipal principal, string scope)
    {
        var scopes = principal.FindFirstValue("scopes") ?? string.Empty;
        return scopes.Split(' ').Contains(scope, StringComparer.OrdinalIgnoreCase);
    }
}