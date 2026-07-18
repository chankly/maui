using FluentValidation;
using HSoft.Boardgame.Api.Application.Queries;
using HSoft.Boardgame.Api.Application.Repositories;

namespace HSoft.Boardgame.Api.Application.Validators.Queries;

public class GetGameSessionDetailQueryValidator : AbstractValidator<GetGameSessionDetailQuery>
{
    public GetGameSessionDetailQueryValidator(IGameSessionRepository repository)
    {
        RuleFor(x => x.GameSessionId)
            .MustAsync(async (gameSessionId, cancellationToken) =>
            {
                var session = await repository.GetByIdAsync(gameSessionId, cancellationToken);
                return session is not null;
            })
            .WithMessage("La partida no existe.");
    }
}
