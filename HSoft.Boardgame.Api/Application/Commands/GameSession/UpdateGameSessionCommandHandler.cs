using CSharpFunctionalExtensions;
using HSoft.Boardgame.Api.Application.Repositories;
using HSoft.Boardgame.Models.GameSession.Response;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Commands.GameSession;

public class UpdateGameSessionCommandHandler
    : IRequestHandler<UpdateGameSessionCommand, Result<GameSessionUpdatedResponse>>
{
    private readonly IGameSessionRepository _repository;
    private readonly Serilog.ILogger _logger;

    public UpdateGameSessionCommandHandler(
        IGameSessionRepository repository,
        Serilog.ILogger logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async ValueTask<Result<GameSessionUpdatedResponse>> Handle(
        UpdateGameSessionCommand command,
        CancellationToken cancellationToken)
    {
        try
        {
            var session = await _repository.GetByIdAsync(command.GameSessionId, cancellationToken);

            session!.Update(
                command.Title,
                command.Description,
                command.ScheduledAtUtc,
                command.MaxPlayers,
                command.UserId,
                DateTime.UtcNow);

            _repository.Update(session);
            await _repository.SaveChangesAsync(cancellationToken);

            _logger.Information(
                "GameSession {SessionId} updated by user {UserId}",
                session.Id, command.UserId);

            return Result.Success(new GameSessionUpdatedResponse(session.Id));
        }
        catch (Domain.Exceptions.DomainException ex)
        {
            _logger.Warning(ex, "Domain validation failed updating GameSession {SessionId}", command.GameSessionId);
            return Result.Failure<GameSessionUpdatedResponse>(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error updating GameSession {SessionId}", command.GameSessionId);
            return Result.Failure<GameSessionUpdatedResponse>(
                "Ocurrió un error al actualizar la partida.");
        }
    }
}
