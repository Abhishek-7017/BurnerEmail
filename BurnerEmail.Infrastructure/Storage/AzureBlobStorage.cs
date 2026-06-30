using BurnerEmail.Application.Common.Interfaces;

namespace BurnerEmail.Infrastructure.Storage;

public class AzureBlobStorage : IBlobStorage
{
    public Task DeleteAsync(string key, CancellationToken token = default)
    {
        throw new NotImplementedException();
    }

    public Task<byte[]> DownloadAsync(string key, CancellationToken token = default)
    {
        throw new NotImplementedException();
    }

    public Task<string> GeneratePresignedUrlAsync(string key, DateTime expiresAt, CancellationToken token = default)
    {
        throw new NotImplementedException();
    }

    public Task UploadAsync(string key, byte[] data, string contentType = "application/octet-stream", CancellationToken token = default)
    {
        throw new NotImplementedException();
    }
}
