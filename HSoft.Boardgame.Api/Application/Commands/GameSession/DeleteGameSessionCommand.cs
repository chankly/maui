using CSharpFunctionalExtensions;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Commands.GameSession;

public record DeleteGameSessionCommand : IRequest<Result>
{
    public required Guid GameSessionId { get; init; }
    public required Guid UserId { get; init; }
}
