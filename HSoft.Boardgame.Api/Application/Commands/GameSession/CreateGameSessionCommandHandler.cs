using CSharpFunctionalExtensions;
using HSoft.Boardgame.Api.Application.Repositories;
using HSoft.Boardgame.Api.Domain.Entities;
using HSoft.Boardgame.Models.GameSession.Response;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Commands.GameSession;

public class CreateGameSessionCommandHandler
    : IRequestHandler<CreateGameSessionCommand, Result<GameSessionCreatedResponse>>
{
    private readonly IGameSessionRepository _repository;
    private readonly Serilog.ILogger _logger;

    public CreateGameSessionCommandHandler(
        IGameSessionRepository repository,
        Serilog.ILogger logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async ValueTask<Result<GameSessionCreatedResponse>> Handle(CreateGameSessionCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var session = Domain.Entities.GameSession.Create(
                Guid.NewGuid(),
                command.Title,
                command.Description,
                command.ScheduledAtUtc,
                command.MaxPlayers,
                command.UserId,
                DateTime.UtcNow);

            await _repository.AddAsync(session, cancellationToken);
            await _repository.SaveChangesAsync(cancellationToken);

            _logger.Information(
                "GameSession {SessionId} created by user {UserId}",
                session.Id, command.UserId);

            return Result.Success(new GameSessionCreatedResponse(session.Id));
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error creating GameSession for user {UserId}", command.UserId);
            return Result.Failure<GameSessionCreatedResponse>(
                "Ocurrió un error al crear la partida.");
        }
    }
}
