// using BurnerEmail.Api.Extensions;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Domain.Enums;
using System.Security.Claims;

namespace BurnerEmail.Api.Middleware;

/// <summary>
/// Registers <see cref="ICurrentUser"/> as a scoped service that reads
/// identity data from the current HTTP context.
///
/// This decouples Application layer handlers from HttpContext —
/// they call ICurrentUser without knowing anything about HTTP.
/// </summary>
public sealed class HttpContextCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private readonly ClaimsPrincipal? _principal = accessor.HttpContext?.User;

    public bool IsAuthenticated =>
        _principal?.Identity?.IsAuthenticated ?? false;

    public Guid UserId =>
        IsAuthenticated
            ? _principal!.GetUserId()
            : throw new InvalidOperationException("No authenticated user in context.");

    public string Email =>
        IsAuthenticated
            ? _principal!.GetEmail()
            : throw new InvalidOperationException("No authenticated user in context.");

    public PlanTier PlanTier =>
        IsAuthenticated ? _principal!.GetPlanTier() : PlanTier.Free;

    public bool IsMfaVerified =>
        IsAuthenticated && _principal!.IsMfaVerified();

    public string? IpAddress =>
        accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public string? UserAgent =>
        accessor.HttpContext?.Request.Headers.UserAgent.ToString();
}