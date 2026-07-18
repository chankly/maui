using HSoft.Boardgame.Api.Domain.Entities;

namespace HSoft.Boardgame.Api.Application.Repositories;

public interface IGameSessionRepository
{
    Task<GameSession?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(GameSession gameSession, CancellationToken cancellationToken = default);

    void Update(GameSession gameSession);

    void Delete(GameSession gameSession);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<List<GameSession>> GetByDateRangeAsync(
        DateTime startDateUtc,
        DateTime endDateUtc,
        CancellationToken cancellationToken = default);
}
