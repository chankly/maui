using HSoft.Boardgame.Api.Application.Repositories;
using HSoft.Boardgame.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HSoft.Boardgame.Api.Persistence.Repositories;

public class GameSessionRepository : IGameSessionRepository
{
    private readonly AppDbContext _context;

    public GameSessionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<GameSession?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.GameSessions
            .Include(gs => gs.Participants)
                .ThenInclude(p => p.User)
            .FirstOrDefaultAsync(gs => gs.Id == id, cancellationToken);
    }

    public async Task AddAsync(GameSession gameSession, CancellationToken cancellationToken = default)
    {
        await _context.GameSessions.AddAsync(gameSession, cancellationToken);
    }

    public void Update(GameSession gameSession)
    {
        _context.GameSessions.Update(gameSession);
    }

    public void Delete(GameSession gameSession)
    {
        _context.GameSessions.Remove(gameSession);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<GameSession>> GetByDateRangeAsync(
        DateTime startDateUtc,
        DateTime endDateUtc,
        CancellationToken cancellationToken = default)
    {
        return await _context.GameSessions
            .Include(gs => gs.Participants)
            .Include(gs => gs.CreatedByUser)
            .Where(gs => gs.ScheduledAtUtc >= startDateUtc && gs.ScheduledAtUtc <= endDateUtc)
            .OrderBy(gs => gs.ScheduledAtUtc)
            .ToListAsync(cancellationToken);
    }
}
