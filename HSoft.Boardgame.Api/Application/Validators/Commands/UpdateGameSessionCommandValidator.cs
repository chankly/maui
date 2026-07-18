using FluentValidation;
using HSoft.Boardgame.Api.Application.Commands.GameSession;
using HSoft.Boardgame.Api.Application.Repositories;

namespace HSoft.Boardgame.Api.Application.Validators.Commands;

public class UpdateGameSessionCommandValidator : AbstractValidator<UpdateGameSessionCommand>
{
    public UpdateGameSessionCommandValidator(IGameSessionRepository repository)
    {
        RuleFor(x => x)
            .CustomAsync(async (command, context, cancellationToken) =>
            {
                var session = await repository.GetByIdAsync(command.GameSessionId, cancellationToken);

                if (session is null)
                {
                    context.AddFailure(nameof(command.GameSessionId), "La partida no existe.");
                    return;
                }

                if (command.MaxPlayers < session.Participants.Count)
                {
                    context.AddFailure(
                        nameof(command.MaxPlayers),
                        "No se puede reducir el aforo por debajo del número actual de participantes.");
                }
            });
    }
}
