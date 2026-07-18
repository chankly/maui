using CSharpFunctionalExtensions;
using HSoft.Boardgame.Api.Application.Repositories;
using HSoft.Boardgame.Models.GameSession.Response;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Queries;

public class GetGameSessionDetailQueryHandler
    : IRequestHandler<GetGameSessionDetailQuery, Result<GameSessionDetailResponse>>
{
    private readonly IGameSessionRepository _repository;
    private readonly Serilog.ILogger _logger;

    public GetGameSessionDetailQueryHandler(
        IGameSessionRepository repository,
        Serilog.ILogger logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async ValueTask<Result<GameSessionDetailResponse>> Handle(
        GetGameSessionDetailQuery query,
        CancellationToken cancellationToken)
    {
        try
        {
            var session = await _repository.GetByIdAsync(query.GameSessionId, cancellationToken);

            if (session is null)
            {
                return Result.Failure<GameSessionDetailResponse>("La partida no existe.");
            }

            var response = new GameSessionDetailResponse
            {
                Title = session.Title,
                Description = session.Description,
                ScheduledAtUtc = session.ScheduledAtUtc,
                IsFull = session.IsFull(),
                Owner = new UserInfo
                {
                    Id = session.CreatedByUser?.Id ?? session.CreatedByUserId,
                    DisplayName = session.CreatedByUser?.DisplayName,
                    Email = session.CreatedByUser?.Email ?? string.Empty
                },
                Participants = session.Participants
                    .Select(p => new ParticipantInfo
                    {
                        UserId = p.UserId,
                        DisplayName = p.User?.DisplayName,
                        Email = p.User?.Email ?? string.Empty,
                        JoinedAtUtc = p.JoinedAtUtc
                    })
                    .ToList()
            };

            return Result.Success(response);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error getting detail for GameSession {SessionId}", query.GameSessionId);
            return Result.Failure<GameSessionDetailResponse>(
                "Ocurrió un error al obtener el detalle de la partida.");
        }
    }
}
