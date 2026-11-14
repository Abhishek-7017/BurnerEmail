using BurnerEmail.Domain.Entities;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Domain.Interfaces.Repositories;
using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace BurnerEmail.Application.Features.Email.Commands.CreateEmail;

public sealed record CreateBurnerAddressCommand : IRequest<CreateBurnerAddressResult>;

public sealed record CreateBurnerAddressResult(
    Guid Id,
    string EmailAddress,
    string Status,
    DateTime CreatedAtUtc);

public sealed class CreateBurnerAddressValidator : AbstractValidator<CreateBurnerAddressCommand>
{
    public CreateBurnerAddressValidator()
    {
        // No user input currently requires validation.
        // Authentication is handled by the API authorization layer.
    }
}

public sealed class CreateBurnerAddressCommandHandler(ICurrentUser currentUser, IBurnerAddressRepository burnerAddressRepository, IUnitOfWork unitOfWork, IBurnerAddressGenerator addressGenerator, ICacheService cache) : IRequestHandler<CreateBurnerAddressCommand, CreateBurnerAddressResult>
{
    private const string DefaultDomain = "burner.example.com";

    private const int MaxGenerationAttempts = 10;

    public async Task<CreateBurnerAddressResult> Handle(CreateBurnerAddressCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated)
            throw new UnauthorizedException();

        var userId = currentUser.UserId;

        if (userId == Guid.Empty)
            throw new UnauthorizedException();

        // Example limit.
        // Replace this with the user's actual PlanTier lookup/service.
        var activeCount = await burnerAddressRepository.CountActiveByUserIdAsync(userId, cancellationToken);

        const int maxAddresses = 10;

        if (activeCount >= maxAddresses)
        {
            throw new BusinessRuleException(
                "You have reached the maximum number of active burner addresses.");
        }

        for (var attempt = 0; attempt < MaxGenerationAttempts; attempt++)
        {
            var localPart = addressGenerator.GenerateLocalPart();

            var exists =
                await burnerAddressRepository.ExistsAsync(
                    localPart,
                    DefaultDomain,
                    cancellationToken);

            if (exists)
                continue;

            var now = DateTime.UtcNow;

            var burnerAddress = BurnerAddress.Create(
                userId,
                localPart,
                DefaultDomain,
                now);

            await burnerAddressRepository.AddAsync(
                burnerAddress,
                cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            // Invalidate cached address list.
            // await cache.RemoveAsync(
            //     $"burners:{userId}",
            //     cancellationToken);

            return new CreateBurnerAddressResult(
                burnerAddress.Id,
                burnerAddress.EmailAddress,
                burnerAddress.Status.ToString(),
                burnerAddress.CreatedAtUtc);
        }
        throw new ConflictException(
            "Unable to generate a unique burner address. Please try again.");
    }
}
