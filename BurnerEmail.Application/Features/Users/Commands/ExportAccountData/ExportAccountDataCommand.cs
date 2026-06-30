using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Domain.Interfaces.Repositories;
using MediatR;

namespace BurnerEmail.Application.Features.Users.Commands.ExportAccountData;

// ── Command ────────────────────────────────────────────────────────────────────

public sealed record ExportAccountDataCommand : IRequest<ExportAccountDataResult>;

public sealed record ExportAccountDataResult(
    string DownloadUrl, // Pre-signed blob URL, valid for 1 hour
    DateTime ExpiresAt
);

// ── Handler ────────────────────────────────────────────────────────────────────

public sealed class ExportAccountDataCommandHandler(
    IUserRepository userRepository,
    IAccountDataExporter exporter,
    IBlobStorage blobStorage,
    IAuditLogger auditLogger,
    ICurrentUser currentUser)
    : IRequestHandler<ExportAccountDataCommand, ExportAccountDataResult>
{
    public async Task<ExportAccountDataResult> Handle(
        ExportAccountDataCommand cmd, CancellationToken token)
    {
        var user = await userRepository.GetByIdAsync(currentUser.UserId, token)
                   ?? throw new NotFoundException("User", currentUser.UserId);

        // Build the export package (profile + burners + emails + rules)
        var exportBytes = await exporter.BuildExportZipAsync(user.Id, token);

        // Store to blob with a short-lived key
        var blobKey = $"exports/{user.Id}/{DateTime.UtcNow:yyyyMMddHHmmss}_export.zip";
        await blobStorage.UploadAsync(blobKey, exportBytes, contentType: "application/zip", token);

        var expiresAt = DateTime.UtcNow.AddHours(1);
        var downloadUrl = await blobStorage.GeneratePresignedUrlAsync(blobKey, expiresAt, token);

        await auditLogger.LogAsync(new AuditEntry(
            Action: "user.data_exported",
            UserId: user.Id,
            IpAddress: currentUser.IpAddress,
            Details: new { ExpiresAt = expiresAt }
        ), token);

        return new ExportAccountDataResult(downloadUrl, expiresAt);
    }
}

