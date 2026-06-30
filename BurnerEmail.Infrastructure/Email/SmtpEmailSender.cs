using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Application.Common.Options;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace BurnerEmail.Infrastructure.Email;

public class SmtpEmailSender(IOptions<EmailOptions> emailOptions) : IEmailSender
{
    public Task SendAccountDeletionConfirmationAsync(string toEmail, CancellationToken token = default)
    {
        throw new NotImplementedException();
    }

    public async Task SendEmailVerificationAsync(string toEmail, string verificationLink, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toEmail);
        ArgumentException.ThrowIfNullOrWhiteSpace(verificationLink);

        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(emailOptions.Value.FromName,emailOptions.Value.FromEmail));

        message.To.Add(MailboxAddress.Parse(toEmail));

        message.Subject = "Verify your BurnerEmail account";

        message.Body = new BodyBuilder
        {
            HtmlBody = $@"
<html>
<body style='font-family: Arial'>
    <h2>Welcome to BurnerEmail!</h2>

    <p>Thank you for registering.</p>

    <p>Please click the button below to verify your email address.</p>

    <p>
        <a href='{verificationLink}'
           style='background:#2563eb;
                  color:white;
                  padding:12px 20px;
                  text-decoration:none;
                  border-radius:6px;'>
            Verify Email
        </a>
    </p>

    <p>
        If the button doesn't work, copy and paste the following URL into your browser:
    </p>

    <p>{verificationLink}</p>

    <hr/>

    <small>
        This verification link expires in 24 hours.
    </small>
</body>
</html>"
        }.ToMessageBody();

        using var smtp = new SmtpClient();

        await smtp.ConnectAsync(emailOptions.Value.Host,emailOptions.Value.Port,SecureSocketOptions.None,token);

        //await smtp.AuthenticateAsync(emailOptions.Value.Username,emailOptions.Value.Password,token);

        await smtp.SendAsync(message, token);

        await smtp.DisconnectAsync(true, token);
    }

    public Task SendLoginAlertAsync(string toEmail, string ipAddress, DateTime loginAt, CancellationToken token = default)
    {
        throw new NotImplementedException();
    }

    public Task SendMfaEnabledNoticeAsync(string toEmail, CancellationToken token = default)
    {
        throw new NotImplementedException();
    }

    public Task SendPasswordResetAsync(string toEmail, string resetLink, CancellationToken token = default)
    {
        throw new NotImplementedException();
    }
}
