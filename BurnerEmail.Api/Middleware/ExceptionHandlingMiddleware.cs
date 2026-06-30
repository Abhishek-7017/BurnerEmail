using BurnerEmail.Api.DTOs.Responses;
using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Domain.Exceptions;
using FluentValidation;

namespace BurnerEmail.Api.Middleware;

/// <summary>
/// Centralized exception → HTTP response mapper.
/// Sits at the very start of the middleware pipeline so it catches everything.
///
/// Clients always receive a consistent ApiResponse shape regardless of
/// where in the pipeline the exception originated.
/// </summary>
public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var requestId = context.TraceIdentifier;

        var (statusCode, errorCode, message, fieldErrors) = exception switch
        {
            // ── FluentValidation ────────────────────────────────────────────
            ValidationException ve => (
                StatusCodes.Status400BadRequest,
                "validation_failed",
                "One or more validation errors occurred.",
                ve.Errors
                    .GroupBy(e => e.PropertyName)
                    .Select(g => new FieldError(
                        ToCamelCase(g.Key),
                        string.Join("; ", g.Select(e => e.ErrorMessage))))
                    .ToList()
                    .AsReadOnly() as IReadOnlyList<FieldError>
            ),

            // ── Application exceptions ───────────────────────────────────────
            NotFoundException nfe => (
                StatusCodes.Status404NotFound, "not_found", nfe.Message, null),

            UnauthorizedException ue => (
                StatusCodes.Status401Unauthorized, "unauthorized", ue.Message, null),

            ForbiddenException fe => (
                StatusCodes.Status403Forbidden, "forbidden", fe.Message, null),

            ConflictException ce => (
                StatusCodes.Status409Conflict, "conflict", ce.Message, null),

            BusinessRuleException bre => (
                StatusCodes.Status422UnprocessableEntity, "business_rule_violation", bre.Message, null),

            AccountLockedException ale => (
                StatusCodes.Status423Locked, "account_locked", ale.Message, null),

            // ── Domain exceptions ────────────────────────────────────────────
            DomainException de => (
                StatusCodes.Status422UnprocessableEntity, "domain_error", de.Message, null),

            // ── Unknown ──────────────────────────────────────────────────────
            _ => (
                StatusCodes.Status500InternalServerError,
                "internal_error",
                "An unexpected error occurred. Please try again.",
                null)
        };

        // Log 5xx errors with full stack trace; 4xx are expected, log at debug
        if (statusCode >= 500)
        {
            logger.LogError(exception,"Unhandled exception on {Method} {Path} [RequestId: {RequestId}]",context.Request.Method, context.Request.Path, requestId);
        }
        else
        {
            logger.LogDebug(exception,"{ExceptionType} on {Method} {Path}: {Message}", exception.GetType().Name, context.Request.Method, context.Request.Path, exception.Message);
        }

        var response = ApiResponse<object>.Fail(
            new ApiError(errorCode, message, fieldErrors));

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        // Add RequestId header so clients can reference it in support tickets
        context.Response.Headers.Append("X-Request-Id", requestId);

        await context.Response.WriteAsJsonAsync(response);
    }

    private static string ToCamelCase(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        return char.ToLowerInvariant(s[0]) + s[1..];
    }
}