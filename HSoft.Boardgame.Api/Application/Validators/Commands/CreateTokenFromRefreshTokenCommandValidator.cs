using FluentValidation;
using HSoft.Boardgame.Api.Application.Commands.Authentication;
using HSoft.Boardgame.Api.Application.Repositories;

namespace HSoft.Boardgame.Api.Application.Validators.Commands;

public class CreateTokenFromRefreshTokenCommandValidator
    : AbstractValidator<CreateTokenFromRefreshTokenCommand>
{
    public CreateTokenFromRefreshTokenCommandValidator(IRefreshTokenRepository repository)
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty()
            .WithMessage("El token de actualización es obligatorio.")
            .MustAsync(async (refreshToken, cancellationToken) =>
            {
                var existing = await repository.GetByTokenAsync(refreshToken, cancellationToken);
                return existing is not null && existing.IsActive;
            })
            .WithMessage("El token de actualización no es válido o ha expirado.");
    }
}
