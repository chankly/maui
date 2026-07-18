using CSharpFunctionalExtensions;
using HSoft.Boardgame.Models.GameSession.Response;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Queries;

public record GetGameSessionDetailQuery : IRequest<Result<GameSessionDetailResponse>>
{
    public required Guid GameSessionId { get; init; }
}
