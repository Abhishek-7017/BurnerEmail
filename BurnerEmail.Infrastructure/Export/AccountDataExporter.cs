using BurnerEmail.Application.Common.Interfaces;

namespace BurnerEmail.Infrastructure.Export;

public class AccountDataExporter : IAccountDataExporter
{
    public Task<byte[]> BuildExportZipAsync(Guid userId, CancellationToken token)
    {
        throw new NotImplementedException();
    }
}
