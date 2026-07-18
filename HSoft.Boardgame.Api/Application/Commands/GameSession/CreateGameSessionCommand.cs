using CSharpFunctionalExtensions;
using HSoft.Boardgame.Models.GameSession.Response;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Commands.GameSession;

public record CreateGameSessionCommand : IRequest<Result<GameSessionCreatedResponse>>
{
    public required Guid UserId { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public required DateTime ScheduledAtUtc { get; init; }
    public required int MaxPlayers { get; init; }
}
