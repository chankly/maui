using CSharpFunctionalExtensions;
using HSoft.Boardgame.Api.Application.Repositories;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Commands.GameSession;

public class DeleteGameSessionCommandHandler
    : IRequestHandler<DeleteGameSessionCommand, Result>
{
    private readonly IGameSessionRepository _repository;
    private readonly Serilog.ILogger _logger;

    public DeleteGameSessionCommandHandler(
        IGameSessionRepository repository,
        Serilog.ILogger logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async ValueTask<Result> Handle(
        DeleteGameSessionCommand command,
        CancellationToken cancellationToken)
    {
        try
        {
            var session = await _repository.GetByIdAsync(command.GameSessionId, cancellationToken)
                ?? throw new InvalidOperationException("La partida no existe.");

            session.EnsureCreatedBy(command.UserId);

            _repository.Delete(session);
            await _repository.SaveChangesAsync(cancellationToken);

            _logger.Information(
                "GameSession {SessionId} deleted by user {UserId}",
                command.GameSessionId, command.UserId);

            return Result.Success();
        }
        catch (Domain.Exceptions.DomainException ex)
        {
            _logger.Warning(ex, "User {UserId} is not the creator of GameSession {SessionId}",
                command.UserId, command.GameSessionId);
            return Result.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error deleting GameSession {SessionId}", command.GameSessionId);
            return Result.Failure("Ocurrió un error al eliminar la partida.");
        }
    }
}
