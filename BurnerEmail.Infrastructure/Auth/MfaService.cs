using BurnerEmail.Application.Common.Interfaces;

namespace BurnerEmail.Infrastructure.Auth;

public class MfaService : IMfaService
{
    public BackupCodeResult GenerateBackupCodes()
    {
        throw new NotImplementedException();
    }

    public MfaSetupResult GenerateSetup(string userEmail)
    {
        throw new NotImplementedException();
    }

    public bool ValidateBackupCode(IEnumerable<string> hashedBackupCodes, string code, out string matchedHash)
    {
        throw new NotImplementedException();
    }

    public bool ValidateTotp(string plaintextSecret, string code)
    {
        throw new NotImplementedException();
    }
}
