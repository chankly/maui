using CSharpFunctionalExtensions;
using HSoft.Boardgame.Models.GameSession.Response;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Commands.GameSession;

public record UpdateGameSessionCommand : IRequest<Result<GameSessionUpdatedResponse>>
{
    public required Guid GameSessionId { get; init; }
    public required Guid UserId { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public int MaxPlayers { get; init; }
    public required DateTime ScheduledAtUtc { get; init; }
}
