namespace BurnerEmail.Application.Common.Interfaces;

public interface IAuditLogger
{
    Task LogAsync(AuditEntry entry, CancellationToken token = default);
}
