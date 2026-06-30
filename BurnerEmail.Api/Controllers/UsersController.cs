using BurnerEmail.Api.DTOs.Requests.Users;
using BurnerEmail.Api.DTOs.Responses;
using BurnerEmail.Api.DTOs.Responses.Users;
using BurnerEmail.Api.Filters;
using BurnerEmail.Application.Features.Users.Commands.ChangePassword;
using BurnerEmail.Application.Features.Users.Commands.DeleteAccount;
using BurnerEmail.Application.Features.Users.Commands.ExportAccountData;
using BurnerEmail.Application.Features.Users.Commands.UpdateProfile;
using BurnerEmail.Application.Features.Users.Queries.GetProfile;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BurnerEmail.Api.Controllers;

/// <summary>
/// Manages the authenticated user's own profile and account settings.
///
/// All endpoints require authentication.
/// Destructive operations additionally require MFA verification when MFA is enabled.
/// </summary>
[ApiController]
[Route("api/users")]
[Authorize]
[Produces("application/json")]
public sealed class UsersController(IMediator mediator) : ControllerBase
{
    // ── Profile ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Get the current user's profile.
    /// </summary>
    /// <response code="200">User profile data.</response>
    [HttpGet("me")]
    [ProducesResponseType(typeof(ApiResponse<UserProfileResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfile(CancellationToken token)
    {
        var result = await mediator.Send(new GetProfileQuery(), token);

        return Ok(ApiResponse.Ok(new UserProfileResponse(
            Id: result.Id,
            Email: result.Email,
            EmailVerified: result.EmailVerified,
            FullName: result.FullName,
            Timezone: result.Timezone,
            Locale: result.Locale,
            MfaEnabled: result.MfaEnabled,
            PlanTier: result.PlanTier.ToString().ToLower(),
            LastLoginAt: result.LastLoginAt,
            LastLoginIp: MaskIpAddress(result.LastLoginIp),
            CreatedAt: result.CreatedAt)));
    }

    /// <summary>
    /// Update profile fields.
    /// All fields are optional — only provided fields are updated (PATCH semantics).
    /// </summary>
    /// <response code="200">Updated profile values.</response>
    /// <response code="400">Validation error (e.g. invalid timezone).</response>
    [HttpPatch("me")]
    [ProducesResponseType(typeof(ApiResponse<UpdateProfileResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request,CancellationToken token)
    {
        var command = new UpdateProfileCommand(
            request.FullName,
            request.Timezone,
            request.Locale);

        var result = await mediator.Send(command, token);

        return Ok(ApiResponse.Ok(new UpdateProfileResponse(
            FullName: result.FullName,
            Timezone: result.Timezone,
            Locale: result.Locale)));
    }

    // ── Password ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Change the authenticated user's password.
    /// Requires the current password for verification.
    /// All other sessions are revoked on success.
    /// </summary>
    /// <response code="204">Password changed. Other sessions revoked.</response>
    /// <response code="401">Current password is incorrect.</response>
    [HttpPost("me/change-password")]
    [RequireMfa]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request,CancellationToken token)
    {
        var command = new ChangePasswordCommand(request.CurrentPassword,request.NewPassword);

        await mediator.Send(command, token);
        return NoContent();
    }

    // ── GDPR: Data Export ──────────────────────────────────────────────────────

    /// <summary>
    /// Request a full export of all account data (GDPR Article 20 — Data Portability).
    ///
    /// Returns a pre-signed download URL valid for 1 hour.
    /// The ZIP archive contains:
    ///   - profile.json
    ///   - burner-addresses.json
    ///   - forwarding-rules.json
    ///   - emails/ (individual .eml files)
    ///   - audit-log.json
    /// </summary>
    /// <response code="200">Download URL for the data export.</response>
    [HttpPost("me/export")]
    [ProducesResponseType(typeof(ApiResponse<ExportDataResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportAccountData(CancellationToken token)
    {
        var result = await mediator.Send(new ExportAccountDataCommand(), token);

        return Ok(ApiResponse.Ok(new ExportDataResponse(
            DownloadUrl: result.DownloadUrl,
            ExpiresAt: result.ExpiresAt,
            Message: "Your data export is ready. The download link expires in 1 hour.")));
    }

    // ── GDPR: Account Deletion ─────────────────────────────────────────────────

    /// <summary>
    /// Permanently delete the account (GDPR Article 17 — Right to Erasure).
    ///
    /// This action:
    /// - Immediately anonymises all personal data
    /// - Deletes all burner addresses (stops receiving email)
    /// - Cancels any active subscription
    /// - Revokes all sessions
    /// - Sends a deletion confirmation email
    ///
    /// <b>This action is irreversible.</b>
    ///
    /// Requires: current password + typing the phrase "DELETE MY ACCOUNT"
    /// </summary>
    /// <response code="204">Account deleted.</response>
    /// <response code="401">Password incorrect.</response>
    [HttpDelete("me")]
    [RequireMfa]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DeleteAccount(
        [FromBody] DeleteAccountRequest request,
        CancellationToken token)
    {
        var command = new DeleteAccountCommand(request.Password, request.ConfirmPhrase);
        await mediator.Send(command, token);

        // Clear authentication cookies
        Response.Cookies.Delete("__refresh_token");

        return NoContent();
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Masks the last octet of an IPv4 address or last group of IPv6
    /// before returning it to the client — reduces PII exposure in API responses.
    /// e.g. "203.0.113.42" → "203.0.113.xxx"
    /// </summary>
    private static string? MaskIpAddress(string? ip)
    {
        if (ip is null) return null;

        // IPv4
        var parts = ip.Split('.');
        if (parts.Length == 4)
        {
            parts[3] = "xxx";
            return string.Join('.', parts);
        }

        // IPv6 — mask last group
        var v6parts = ip.Split(':');
        if (v6parts.Length > 1)
        {
            v6parts[^1] = "xxxx";
            return string.Join(':', v6parts);
        }

        return ip;
    }
}