using HSoft.Boardgame.Api.Domain.Entities;

namespace HSoft.Boardgame.Api.Application.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<User?> GetByGoogleSubjectIdAsync(string googleSubjectId, CancellationToken cancellationToken = default);

    Task<bool> ExistsByGoogleSubjectIdAsync(string googleSubjectId, CancellationToken cancellationToken = default);

    Task AddAsync(User user, CancellationToken cancellationToken = default);

    void Update(User user);

    void Delete(User user);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
