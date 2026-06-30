namespace BurnerEmail.Application.Common.Interfaces;

public interface IAccountDataExporter
{
    /// <summary>
    /// Collects all user data (profile, burners, emails, rules, audit logs)
    /// and packs it into a ZIP archive containing JSON + EML files.
    /// </summary>
    Task<byte[]> BuildExportZipAsync(Guid userId, CancellationToken token);
}
