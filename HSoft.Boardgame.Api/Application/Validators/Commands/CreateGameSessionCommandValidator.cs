using FluentValidation;
using HSoft.Boardgame.Api.Application.Commands.GameSession;

namespace HSoft.Boardgame.Api.Application.Validators.Commands;

public class CreateGameSessionCommandValidator : AbstractValidator<CreateGameSessionCommand>
{
    public CreateGameSessionCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("El título es obligatorio.")
            .MaximumLength(200)
            .WithMessage("El título no puede superar los 200 caracteres.");

        RuleFor(x => x.ScheduledAtUtc)
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("La partida debe programarse en el futuro.");

        RuleFor(x => x.MaxPlayers)
            .GreaterThan(0)
            .WithMessage("El número máximo de jugadores debe ser mayor que 0.");
    }
}
