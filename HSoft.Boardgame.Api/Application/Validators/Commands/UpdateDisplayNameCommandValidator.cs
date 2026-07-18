using FluentValidation;
using HSoft.Boardgame.Api.Application.Commands.User;
using HSoft.Boardgame.Api.Application.Repositories;

namespace HSoft.Boardgame.Api.Application.Validators.Commands;

public class UpdateDisplayNameCommandValidator : AbstractValidator<UpdateDisplayNameCommand>
{
    public UpdateDisplayNameCommandValidator(IUserRepository repository)
    {
        RuleFor(x => x.UserId)
            .MustAsync(async (userId, cancellationToken) =>
            {
                var user = await repository.GetByIdAsync(userId, cancellationToken);
                return user is not null;
            })
            .WithMessage("Usuario no encontrado.");

        RuleFor(x => x.DisplayName)
            .NotEmpty()
            .WithMessage("El nombre de usuario es obligatorio.")
            .MaximumLength(100)
            .WithMessage("El nombre de usuario no puede superar los 100 caracteres.");
    }
}
