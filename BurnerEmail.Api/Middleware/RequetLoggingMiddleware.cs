using BurnerEmail.Application.Common.Interfaces;

namespace BurnerEmail.Api.Middleware;

public class RequetLoggingMiddleware : IAuditLogger
{
    public Task LogAsync(AuditEntry entry, CancellationToken token = default)
    {
        throw new NotImplementedException();
    }
}
