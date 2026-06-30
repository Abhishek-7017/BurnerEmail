namespace BurnerEmail.Application.Common.Interfaces;

public interface IMfaService
{
    /// <summary>Generates a new TOTP secret and returns it with a provisioning URI.</summary>
    MfaSetupResult GenerateSetup(string userEmail);

    /// <summary>Validates a 6-digit TOTP code against the (plaintext) secret.</summary>
    bool ValidateTotp(string plaintextSecret, string code);

    /// <summary>Generates 10 single-use backup codes, returning plaintext versions for display.</summary>
    BackupCodeResult GenerateBackupCodes();

    /// <summary>Checks if the given code matches any unused backup code hash.</summary>
    bool ValidateBackupCode(IEnumerable<string> hashedBackupCodes, string code, out string matchedHash);
}
