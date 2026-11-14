namespace BurnerEmail.Api.DTOs.Responses;

public sealed record BurnerAddressResponse(
    Guid Id,
    string EmailAddress,
    string Status,
    DateTime CreatedAtUtc);
