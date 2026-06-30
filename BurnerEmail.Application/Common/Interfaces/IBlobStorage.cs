namespace BurnerEmail.Application.Common.Interfaces;

public interface IBlobStorage
{
    Task UploadAsync(string key, byte[] data, string contentType = "application/octet-stream",
        CancellationToken token = default);

    Task<byte[]> DownloadAsync(string key, CancellationToken token = default);

    Task<string> GeneratePresignedUrlAsync(string key, DateTime expiresAt,
        CancellationToken token = default);

    Task DeleteAsync(string key, CancellationToken token = default);
}
