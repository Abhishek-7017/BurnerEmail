using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Domain.Interfaces;
using BurnerEmail.Domain.Interfaces.Repositories;
using MediatR;

namespace BurnerEmail.Application.Features.Auth.Commands.Verify;

public sealed record VerifyEmailCommand
(
    string Token
): IRequest;

public sealed class VerifyEmailHandler(IUserRepository userRepository, IUnitOfWork unitOfWork) : IRequestHandler<VerifyEmailCommand>
{
    public async Task Handle(VerifyEmailCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByVerificationTokenAsync(request.Token,cancellationToken);

        if (user is null)
        {
            throw new NotFoundException("Verification link is invalid.");
        }

        if (user.EmailVerified)
            throw new BusinessRuleException("Email is already verified.");

        if (user.EmailVerificationTokenExpiresAt < DateTime.UtcNow)
            throw new BusinessRuleException("Verification link has expired.");

        user.VerifyEmail();

        userRepository.Update(user);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

