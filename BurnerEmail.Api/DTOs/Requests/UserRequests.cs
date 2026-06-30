using System.ComponentModel.DataAnnotations;

namespace BurnerEmail.Api.DTOs.Requests.Users;

public sealed record UpdateProfileRequest(
    string? FullName,
    string? Timezone,
    string? Locale
);

public sealed record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required] string NewPassword
);

public sealed record DeleteAccountRequest(
    [Required] string Password,
    [Required] string ConfirmPhrase // Must be "DELETE MY ACCOUNT"
);