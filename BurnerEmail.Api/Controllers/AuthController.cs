using BurnerEmail.Api.DTOs.Requests.Auth;
using BurnerEmail.Api.DTOs.Responses;
using BurnerEmail.Api.DTOs.Responses.Auth;
//using BurnerEmail.Api.Extensions;
using BurnerEmail.Api.Filters;
using BurnerEmail.Application.Features.Auth.Commands.DisableMfa;
using BurnerEmail.Application.Features.Auth.Commands.EnableMfa;
using BurnerEmail.Application.Features.Auth.Commands.Login;
using BurnerEmail.Application.Features.Auth.Commands.Logout;
using BurnerEmail.Application.Features.Auth.Commands.RefreshToken;
using BurnerEmail.Application.Features.Auth.Commands.Register;
using BurnerEmail.Application.Features.Auth.Commands.ResetPassword;
using BurnerEmail.Application.Features.Auth.Commands.Verify;
using BurnerEmail.Application.Features.Auth.Queries.GetSessions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BurnerEmail.Api.Controllers;

/// <summary>
/// <para>Handles all authentication and session management operations.</para>
/// <para>
/// Public endpoints  : /register, /login, /refresh, /password/reset, /password/confirm
/// Protected endpoints: /logout, /mfa/*, /sessions/*
/// </para>
/// </summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController(IMediator mediator) : ControllerBase
{
    // ── Registration ───────────────────────────────────────────────────────────

    /// <summary>
    /// Register a new account.
    /// Sends an email verification link — login is blocked until the email is confirmed.
    /// </summary>
    /// <response code="201">Account created. Verification email sent.</response>
    /// <response code="400">Validation error (e.g. weak password).</response>
    /// <response code="409">An account with this email already exists.</response>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(ApiResponse<RegisterResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request,CancellationToken token)
    {
        var command = new RegisterCommand(request.Email, request.Password, request.FullName);
        var result = await mediator.Send(command, token);

        var response = new RegisterResponse(
            UserId: result.UserId,
            Email: result.Email,
            Message: "Account created. Please check your inbox to verify your email address.");

        return CreatedAtAction(actionName: nameof(GetSessions), value: ApiResponse.Ok(response));
    }

    // ── Login ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// <para>Authenticate with email and password.</para>
    /// <para>
    /// If the account has MFA enabled and no <c>totpCode</c> is provided,
    /// the response will contain <c>mfaRequired: true</c> and empty tokens.
    /// The client should prompt for the TOTP code and re-submit.
    /// </para>
    /// </summary>
    /// <response code="200">Tokens issued. Check <c>mfaRequired</c> flag.</response>
    /// <response code="401">Invalid credentials or locked out.</response>
    /// <response code="422">Email not verified.</response>
    /// <response code="423">Account temporarily locked.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status423Locked)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request,CancellationToken token)
    {
        var command = new LoginCommand(
            Email: request.Email,
            Password: request.Password,
            TotpCode: request.TotpCode,
            IpAddress: HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent: Request.Headers.UserAgent.ToString());

        var result = await mediator.Send(command, token);

        if (result.MfaRequired)
        {
            // Partial auth — client must supply TOTP code
            return Ok(ApiResponse.Ok(new LoginResponse(
                AccessToken: string.Empty,
                RefreshToken: null,
                ExpiresInSeconds: 0,
                MfaRequired: true,
                User: new UserSummary(result.UserId, result.Email, null, "unknown", true))));
        }

        // Set refresh token as HttpOnly cookie (more secure than JS-accessible storage)
        SetRefreshTokenCookie(result.RefreshToken);

        return Ok(ApiResponse.Ok(new LoginResponse(
            AccessToken: result.AccessToken,
            RefreshToken: result.RefreshToken, // Also in body for native app clients
            ExpiresInSeconds: result.ExpiresInSeconds,
            MfaRequired: false,
            User: new UserSummary(
                result.UserId, result.Email, null, "free", false))));
    }

    // ── Token Refresh ──────────────────────────────────────────────────────────

    /// <summary>
    /// <para>
    /// Exchange a refresh token for a new access + refresh token pair.
    /// The old refresh token is immediately invalidated (rotation).
    /// </para>
    /// <para>
    /// Accepts the token from either the <c>Authorization</c> body or
    /// the <c>__refresh_token</c> HttpOnly cookie.
    /// </para>
    /// </summary>
    /// <response code="200">New token pair issued.</response>
    /// <response code="401">Invalid or expired refresh token.</response>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<RefreshTokenResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest? request,CancellationToken token)
    {
        // Prefer cookie (set by web client), fall back to body (mobile clients)
        var refreshToken = Request.Cookies["__refresh_token"]
                           ?? request?.RefreshToken;

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return Unauthorized(ApiResponse<object>.Fail(
                new ApiError("missing_token", "Refresh token is required.")));
        }

        var command = new RefreshTokenCommand(
            RefreshToken: refreshToken,
            IpAddress: HttpContext.Connection.RemoteIpAddress?.ToString());

        var result = await mediator.Send(command, token);

        SetRefreshTokenCookie(result.RefreshToken);

        return Ok(ApiResponse.Ok(new RefreshTokenResponse(
            AccessToken: result.AccessToken,
            RefreshToken: result.RefreshToken,
            ExpiresInSeconds: result.ExpiresInSeconds)));
    }

    // ── Logout ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Revoke the current session.
    /// Pass <c>allDevices: true</c> to sign out from every device simultaneously.
    /// </summary>
    /// <response code="204">Session(s) revoked.</response>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest? request,CancellationToken token)
    {
        var refreshToken = Request.Cookies["__refresh_token"] ?? request?.RefreshToken;
        var jti = User.GetJti();

        // Calculate remaining validity for access token blacklisting
        var expClaim = User.FindFirst("exp")?.Value;
        var remainingValidity = expClaim is not null
            ? DateTimeOffset.FromUnixTimeSeconds(long.Parse(expClaim)).UtcDateTime - DateTime.UtcNow
            : TimeSpan.FromMinutes(15);

        var command = new LogoutCommand(
            AccessTokenJti: jti,
            RefreshToken: refreshToken,
            AllDevices: request?.AllDevices ?? false,
            AccessTokenRemainingValidity: remainingValidity > TimeSpan.Zero
                ? remainingValidity
                : TimeSpan.Zero);

        await mediator.Send(command, token);

        // Clear the cookie
        Response.Cookies.Delete("__refresh_token");

        return NoContent();
    }

    // ── MFA ────────────────────────────────────────────────────────────────────

    /// <summary>
    /// <para>Initiate MFA setup — returns a QR code URI and one-time backup codes.</para>
    /// <para>
    /// <b>Step 1</b>: Call with no body. Scan QR with authenticator app.
    /// <b>Step 2</b>: Call with <c>{ "totpCode": "123456" }</c> to confirm and activate.
    /// </para>
    /// <para>Backup codes are shown exactly once — store them securely.</para>
    /// </summary>
    /// <response code="200">Setup data (step 1) or activation confirmed (step 2).</response>
    [HttpPost("mfa/enable")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<MfaSetupResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<MfaConfirmResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> EnableMfa([FromBody] EnableMfaRequest? request,CancellationToken token)
    {
        var command = new EnableMfaCommand(request?.TotpCode);
        var result = await mediator.Send(command, token);

        if (result.IsSetupPhase)
        {
            return Ok(ApiResponse.Ok(new MfaSetupResponse(
                QrCodeUri: result.QrCodeUri!,
                BackupCodes: result.PlaintextBackupCodes!,
                Message: "Scan the QR code with your authenticator app, then confirm with a 6-digit code.")));
        }

        return Ok(ApiResponse.Ok(new MfaConfirmResponse(
            MfaActivated: true,
            Message: "Two-factor authentication has been enabled on your account.")));
    }

    /// <summary>
    /// Disable MFA. Requires current password and a valid TOTP code.
    /// </summary>
    /// <response code="204">MFA disabled.</response>
    [HttpDelete("mfa/disable")]
    [Authorize]
    [RequireMfa]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DisableMfa([FromBody] DisableMfaRequest request,CancellationToken token)
    {
        var command = new DisableMfaCommand(request.Password, request.TotpCode);
        await mediator.Send(command, token);
        return NoContent();
    }

    // ── Password Reset ─────────────────────────────────────────────────────────

    /// <summary>
    /// Request a password reset email.
    /// Always returns 204 regardless of whether the email exists
    /// — prevents email enumeration.
    /// </summary>
    /// <response code="204">Request received (email will be sent if account exists).</response>
    [HttpPost("password/reset")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RequestPasswordReset([FromBody] ResetPasswordRequest request,CancellationToken token)
    {
        await mediator.Send(new ResetPasswordCommand(request.Email), token);
        return NoContent(); // 204 regardless of whether the email exists
    }

    /// <summary>
    /// Complete a password reset using the token from the reset email.
    /// Invalidates all existing sessions on success.
    /// </summary>
    /// <response code="204">Password changed. All sessions revoked.</response>
    /// <response code="422">Invalid or expired reset token.</response>
    [HttpPost("password/confirm")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ConfirmPasswordReset([FromBody] ConfirmPasswordResetRequest request,CancellationToken token)
    {
        var command = new ConfirmPasswordResetCommand(
            request.UserId, request.Token, request.NewPassword);
        await mediator.Send(command, token);
        return NoContent();
    }

    // ── Sessions ───────────────────────────────────────────────────────────────

    /// <summary>
    /// List all active sessions for the authenticated user.
    /// </summary>
    /// <response code="200">List of active sessions.</response>
    [HttpGet("sessions")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SessionResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessions(CancellationToken token)
    {
        var sessions = await mediator.Send(new GetSessionsQuery(), token);

        var response = sessions.Select(s => new SessionResponse(
            SessionId: s.SessionId,
            IpAddress: s.IpAddress,
            CreatedAt: s.CreatedAt,
            ExpiresAt: s.ExpiresAt,
            IsCurrent: s.IsCurrent)).ToList();

        return Ok(ApiResponse.Ok(response));
    }

    /// <summary>
    /// Revoke a specific session by its ID.
    /// Use this to sign out a specific device.
    /// </summary>
    /// <response code="204">Session revoked.</response>
    /// <response code="404">Session not found or doesn't belong to you.</response>
    [HttpDelete("sessions/{sessionId}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeSession([FromRoute] string sessionId,CancellationToken token)
    {
        // We pass this as a targeted logout — using existing RefreshToken revocation
        // with the session ID mapped to the refresh token ID
        var command = new LogoutCommand(
            AccessTokenJti: string.Empty,
            RefreshToken: sessionId,
            AllDevices: false,
            AccessTokenRemainingValidity: TimeSpan.Zero);

        await mediator.Send(command, token);
        return NoContent();
    }

    [AllowAnonymous]
    [HttpGet("verify-email")]
    public async Task<IActionResult> VerifyEmail([FromQuery] string token, CancellationToken cancellationToken)
    {
        await mediator.Send(new VerifyEmailCommand(token),cancellationToken);

        return Ok(new
        {
            success = true,
            message = "Email verified successfully."
        });
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    private void SetRefreshTokenCookie(string refreshToken)
    {
        Response.Cookies.Append("__refresh_token", refreshToken, new CookieOptions
        {
            HttpOnly = true, // Not accessible to JavaScript
            Secure = true, // HTTPS only
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(15),
            Path = "/api/v1/auth/refresh", // Scoped: only sent to refresh endpoint
        });
    }
}