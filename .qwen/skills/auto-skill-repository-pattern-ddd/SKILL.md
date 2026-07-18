---
name: repository-pattern-ddd
description: How to create a repository interface in the Application layer and its EF Core implementation in the Persistence layer for Clean DDD, including the SaveChangesAsync design decision.
source: auto-skill
extracted_at: '2026-07-06T13:54:03.406Z'
---

# Repository Pattern for Clean DDD with EF Core

## Problem

You need to abstract data access behind a repository interface so the Application layer depends on an abstraction (interface), not on EF Core directly. The implementation lives in the Persistence/Infrastructure layer.

## Solution

### 1. Define the interface in `Application/Repositories/`

The interface lives in the **Application** layer because it's an abstraction the application depends on. Methods that modify state use `void` return (the unit of work commits via `SaveChangesAsync`).

```csharp
using Domain.Entities;

namespace Application.Repositories;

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
```

**Key design decisions:**
- **`SaveChangesAsync` is on the repository** — a pragmatic choice for smaller projects. For larger ones, extract an `IUnitOfWork` separate from the repository.
- **`AddAsync` returns `Task`** (not the entity) — EF Core assigns the ID after `SaveChangesAsync`, not at `AddAsync` time. The caller generates the ID via the domain factory method instead.
- **`Update` and `Delete` are sync** — EF Core only tracks entities at `SaveChangesAsync` time.
- **Use `FindFirstValue()` extension** — on `ClaimsPrincipal`, not `FindFirst()?.Value` which returns nullables without clear null handling.

### 2. Implement in `Persistence/Repositories/`

The implementation injects `AppDbContext` and uses `DbSet<T>` for queries.

```csharp
using Application.Repositories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _context.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public async Task<User?> GetByGoogleSubjectIdAsync(string googleSubjectId, CancellationToken cancellationToken = default)
        => await _context.Users.FirstOrDefaultAsync(u => u.GoogleSubjectId == googleSubjectId, cancellationToken);

    public async Task<bool> ExistsByGoogleSubjectIdAsync(string googleSubjectId, CancellationToken cancellationToken = default)
        => await _context.Users.AnyAsync(u => u.GoogleSubjectId == googleSubjectId, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
        => await _context.Users.AddAsync(user, cancellationToken);

    public void Update(User user)
        => _context.Users.Update(user);

    public void Delete(User user)
        => _context.Users.Remove(user);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _context.SaveChangesAsync(cancellationToken);
}
```

### Repository with navigation property includes

When a query needs to eager-load related entities, add `.Include()` calls:

```csharp
using Application.Repositories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Persistence.Repositories;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _context;

    public RefreshTokenRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(RefreshToken refreshToken, CancellationToken ct = default)
        => await _context.RefreshTokens.AddAsync(refreshToken, ct);

    public async Task<RefreshToken?> GetByTokenAsync(string token, CancellationToken ct = default)
        => await _context.RefreshTokens
            .Include(rt => rt.User)           // eager-load the related User entity
            .FirstOrDefaultAsync(rt => rt.Token == token, ct);

    public void Update(RefreshToken refreshToken)
        => _context.RefreshTokens.Update(refreshToken);

    public async Task SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
}
```

### 3. Register in DI

The repository must be registered in `Program.cs` or an IoC extension method:

```csharp
builder.Services.AddScoped<IUserRepository, UserRepository>();
```

### 4. Using the repository from a controller

```csharp
[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly IUserRepository _userRepository;

    public AuthController(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    [HttpGet("google/callback")]
    [Authorize]
    public async Task<IActionResult> GoogleCallback(CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByGoogleSubjectIdAsync(subjectId, cancellationToken);

        if (user is not null)
        {
            user.RegisterLogin(DateTime.UtcNow);
            _userRepository.Update(user);            // marks as modified
            await _userRepository.SaveChangesAsync(cancellationToken); // commits
            return Ok(/* existing user response */);
        }

        var newUser = Domain.Entities.User.Create(/* ... */);
        await _userRepository.AddAsync(newUser, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);
        return Ok(/* new user response */);
    }
}
```

**Important:** Always ensure `AddAsync`/`Update` is followed by `SaveChangesAsync`. EF Core batches changes, but nothing is persisted until `SaveChangesAsync` is called.

## When to separate Unit of Work

For projects with multiple repositories in a single transaction:

```csharp
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

// AppDbContext implements both the DbContext role and IUnitOfWork
public class AppDbContext : DbContext, IUnitOfWork { ... }
```

Then each repository gets `AppDbContext` injected, and the application layer coordinates:

```csharp
await _userRepository.AddAsync(user, ct);
await _gameSessionRepository.AddAsync(session, ct);
await _unitOfWork.SaveChangesAsync(ct); // single commit for both
```

## Common pitfalls

| Pitfall | Fix |
|---|---|
| `FindFirst()` returns nullable `Claim` — calling `.Value` can NPE | Use `FindFirstValue(ClaimTypes.Email)` which returns `string?` |
| `AddAsync` assigns entity to tracker but ID is generated at `SaveChangesAsync` | Generate the ID via domain factory (e.g., `User.Create(Guid.NewGuid(), ...)`) before `AddAsync` |
| Forgetting `SaveChangesAsync` — data isn't persisted | Always call `SaveChangesAsync` after `AddAsync`/`Update`/`Delete` |
| `Update()` marks ALL properties as modified | For partial updates, fetch the entity first, modify properties, then EF tracks only changed ones |
