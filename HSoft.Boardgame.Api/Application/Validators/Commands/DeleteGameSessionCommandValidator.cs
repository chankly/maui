using FluentValidation;
using HSoft.Boardgame.Api.Application.Commands.GameSession;
using HSoft.Boardgame.Api.Application.Repositories;

namespace HSoft.Boardgame.Api.Application.Validators.Commands;

public class DeleteGameSessionCommandValidator : AbstractValidator<DeleteGameSessionCommand>
{
    public DeleteGameSessionCommandValidator(IGameSessionRepository repository)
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


                if (session.CreatedByUserId != command.UserId)
                {
                    context.AddFailure(nameof(command.GameSessionId), "Solo el creador puede borrar la partida.");
                    return;
                }
            });
    }
}
