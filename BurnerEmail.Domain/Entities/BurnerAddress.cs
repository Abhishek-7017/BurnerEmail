using BurnerEmail.Domain.Common;
using BurnerEmail.Domain.Enums;
using BurnerEmail.Domain.Exceptions;

namespace BurnerEmail.Domain.Entities;

public sealed class BurnerAddress : AggregateRoot
{
    private BurnerAddress()
    {
    }

    private BurnerAddress(
        Guid id,
        Guid userId,
        string localPart,
        string domain,
        DateTime createdAtUtc)
    {
        Id = id;
        UserId = userId;
        LocalPart = localPart;
        Domain = domain;
        Status = BurnerAddressStatus.Active;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid UserId { get; private set; }

    public string LocalPart { get; private set; } = null!;

    public string Domain { get; private set; } = null!;

    public BurnerAddressStatus Status { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? ExpiresAtUtc { get; private set; }

    public DateTime? DeletedAtUtc { get; private set; }

    public string EmailAddress => $"{LocalPart}@{Domain}";

    public static BurnerAddress Create(
        Guid userId,
        string localPart,
        string domain,
        DateTime createdAtUtc,
        DateTime? expiresAtUtc = null)
    {
        // if (userId == Guid.Empty)
        // {
        //     throw new DomainException("User is required.");
        // }

        // if (string.IsNullOrWhiteSpace(localPart))
        //     throw new DomainException("Local part is required.");

        // if (string.IsNullOrWhiteSpace(domain))
        //     throw new DomainException("Domain is required.");

        return new BurnerAddress(
            Guid.NewGuid(),
            userId,
            localPart,
            domain,
            createdAtUtc)
        {
            ExpiresAtUtc = expiresAtUtc
        };
    }

    public void Pause()
    {
        // if (Status != BurnerAddressStatus.Active)
        //     throw new DomainException("Only active burner addresses can be paused.");

        Status = BurnerAddressStatus.Paused;
    }

    public void Resume()
    {
        // if (Status != BurnerAddressStatus.Paused)
        //     throw new DomainException("Only paused burner addresses can be resumed.");

        Status = BurnerAddressStatus.Active;
    }

    public void Expire()
    {
        if (Status == BurnerAddressStatus.Deleted)
            return;

        Status = BurnerAddressStatus.Expired;
    }

    public void Delete(DateTime deletedAtUtc)
    {
        if (Status == BurnerAddressStatus.Deleted)
            return;

        Status = BurnerAddressStatus.Deleted;
        DeletedAtUtc = deletedAtUtc;
    }
}
