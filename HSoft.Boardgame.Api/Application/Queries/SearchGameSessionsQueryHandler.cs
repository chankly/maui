using CSharpFunctionalExtensions;
using HSoft.Boardgame.Api.Application.Repositories;
using HSoft.Boardgame.Models.GameSession.Response;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Queries;

public class SearchGameSessionsQueryHandler
    : IRequestHandler<SearchGameSessionsQuery, Result<List<GameSessionSearchResponse>>>
{
    private readonly IGameSessionRepository _repository;
    private readonly Serilog.ILogger _logger;

    public SearchGameSessionsQueryHandler(
        IGameSessionRepository repository,
        Serilog.ILogger logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async ValueTask<Result<List<GameSessionSearchResponse>>> Handle(
        SearchGameSessionsQuery query,
        CancellationToken cancellationToken)
    {
        try
        {
            var sessions = await _repository.GetByDateRangeAsync(
                query.StartDateUtc,
                query.EndDateUtc,
                cancellationToken);

            var response = sessions
                .Select(s => new GameSessionSearchResponse
                {
                    Id = s.Id,
                    Title = s.Title,
                    ScheduledAtUtc = s.ScheduledAtUtc,
                    IsFull = s.IsFull()
                })
                .ToList();

            _logger.Information(
                "Found {Count} game sessions between {Start} and {End}",
                response.Count, query.StartDateUtc, query.EndDateUtc);

            return Result.Success(response);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error searching game sessions");
            return Result.Failure<List<GameSessionSearchResponse>>(
                "Ocurrió un error al buscar las partidas.");
        }
    }
}
