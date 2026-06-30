using BurnerEmail.Api.DTOs.Responses;
// using BurnerEmail.Api.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BurnerEmail.Api.Filters;

/// <summary>
/// Rejects requests where the authenticated user has MFA enabled but did not
/// complete the MFA challenge during login (mfa_verified claim is false).
///
/// Apply to endpoints that perform sensitive operations:
///   - Delete burner address
///   - Delete account
///   - Disable MFA
///   - View/regenerate API keys
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class RequireMfaAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;

        if (!user.Identity?.IsAuthenticated ?? true)
            return; // Let the normal auth middleware handle this

        // Only enforce if the user actually has MFA enabled
        // Users without MFA configured are not affected
        var hasMfaClaim = user.FindFirst("mfa_enabled")?.Value;
        if (hasMfaClaim != "true")
            return;

        if (!user.IsMfaVerified())
        {
            context.Result = new ObjectResult(
                ApiResponse<object>.Fail(new ApiError(
                    Code: "mfa_required",
                    Message:
                    "This action requires MFA verification. Please log in again with your authenticator code.")))
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}