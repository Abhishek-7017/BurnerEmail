namespace BurnerEmail.Application.Common.Interfaces;

public interface IEmailSender
{
    Task SendEmailVerificationAsync(string toEmail, string verificationLink, CancellationToken token = default);
    Task SendPasswordResetAsync(string toEmail, string resetLink, CancellationToken token = default);
    Task SendMfaEnabledNoticeAsync(string toEmail, CancellationToken token = default);
    Task SendAccountDeletionConfirmationAsync(string toEmail, CancellationToken token = default);
    Task SendLoginAlertAsync(string toEmail, string ipAddress, DateTime loginAt, CancellationToken token = default);
}
