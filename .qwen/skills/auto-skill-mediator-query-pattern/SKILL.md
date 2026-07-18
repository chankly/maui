---
name: mediator-query-pattern
description: How to create Mediator.SourceGenerator queries (IRequest<Result<List<T>>> and IRequest<Result<T>>) for read-only operations (search and detail), with query-specific validators, repository methods, and controller endpoints.
source: auto-skill
extracted_at: '2026-07-06T14:39:26.016Z'
---

# Mediator.SourceGenerator: Query Pattern for Read Operations

## Problem

You're using **Mediator.SourceGenerator** (martinothamar package) and need to implement **read-only operations** — search (list) and detail (single item). Commands (Create, Update, Delete) use `ICommand<TResponse>` / `IRequest<TResponse>`, but read operations follow the same `IRequest<TResponse>` interface with their own handler, validator, and repository query methods.

The key difference from commands: queries never mutate state, they return DTO projections, and the controller maps query failures to appropriate HTTP status codes (e.g., `404` for not-found vs `400` for validation errors).

## Solution

### 1. Add a read-only method to the repository interface

Add a query-specific method to `IGameSessionRepository` that filters, orders, and includes navigation properties for the read operation.

```csharp
// Application/Repositories/IGameSessionRepository.cs
public interface IGameSessionRepository
{
    // Existing command methods...
    Task AddAsync(GameSession gameSession, CancellationToken ct = default);
    void Update(GameSession gameSession);
    void Delete(GameSession gameSession);
    Task SaveChangesAsync(CancellationToken ct = default);

    // Read-only query methods:
    Task<List<GameSession>> GetByDateRangeAsync(
        DateTime startDateUtc,
        DateTime endDateUtc,
        CancellationToken cancellationToken = default);

    // GetByIdAsync already exists (for commands) and includes navigation properties
    Task<GameSession?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
```

Implement each query method in `Persistence/Repositories/`:

```csharp
// Persistence/Repositories/GameSessionRepository.cs
public async Task<List<GameSession>> GetByDateRangeAsync(
    DateTime startDateUtc,
    DateTime endDateUtc,
    CancellationToken cancellationToken = default)
{
    return await _context.GameSessions
        .Include(gs => gs.Participants)              // needed for IsFull()
        .Include(gs => gs.CreatedByUser)              // needed for Owner info
        .Where(gs => gs.ScheduledAtUtc >= startDateUtc
                  && gs.ScheduledAtUtc <= endDateUtc)
        .OrderBy(gs => gs.ScheduledAtUtc)
        .ToListAsync(cancellationToken);
}
```

**Key points:**
- Include only the navigation properties the response DTO needs (avoids over-fetching).
- Apply server-side filters (`Where`, `OrderBy`) so the DB does the work.
- The same `GetByIdAsync` used by command handlers can serve the detail query — it already includes `Participants.User` and `CreatedByUser`.

### 2. Create the response DTO in the Models project

Place the response in `HSoft.Boardgame.Models/GameSession/Response/`:

```csharp
// For search/list responses — flat DTO with computed properties
public class GameSessionSearchResponse
{
    public string Title { get; set; } = string.Empty;
    public DateTime ScheduledAtUtc { get; set; }
    public bool IsFull { get; set; }                    // computed from domain entity
}

// For detail responses — nested DTOs with navigation data
public class GameSessionDetailResponse
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
    public bool IsFull { get; set; }

    public UserInfo Owner { get; set; } = null!;
    public List<ParticipantInfo> Participants { get; set; } = new();
}

public class UserInfo
{
    public Guid Id { get; set; }
    public string? DisplayName { get; set; }
    public string Email { get; set; } = string.Empty;
}

public class ParticipantInfo
{
    public Guid UserId { get; set; }
    public string? DisplayName { get; set; }
    public string Email { get; set; } = string.Empty;
    public DateTime JoinedAtUtc { get; set; }
}
```

**Key points:**
- DTOs are in `HSoft.Boardgame.Models` (shared project) so the mobile app can reference them without an API project dependency.
- Domain business methods like `IsFull()` are called during mapping, not serialized from the entity.
- Navigation data (Owner, Participants) is projected into flat DTOs — no circular references.

### 3. Create the Query

A query is a `record` implementing `IRequest<Result<TResponse>>`. Unlike commands, queries never require a `UserId` for authorization — they are authorization-checked at the controller level via `[Authorize]`.

```csharp
// Application/Queries/SearchGameSessionsQuery.cs
using CSharpFunctionalExtensions;
using Mediator;

public record SearchGameSessionsQuery : IRequest<Result<List<GameSessionSearchResponse>>>
{
    public required DateTime StartDateUtc { get; init; }
    public required DateTime EndDateUtc { get; init; }
}

// Application/Queries/GetGameSessionDetailQuery.cs
public record GetGameSessionDetailQuery : IRequest<Result<GameSessionDetailResponse>>
{
    public required Guid GameSessionId { get; init; }
}
```

**Key differences from commands:**
- Namespace is `Application.Queries` (not `Application.Commands`).
- No `UserId` property — read operations don't need creator validation (the endpoint is already `[Authorize]`).
- Return type is `Result<List<T>>` for searches, `Result<T>` for single-item lookups.

### 4. Create the Query Handler

A query handler implements `IRequestHandler<TQuery, Result<TResponse>>` and injects the repository plus a logger. It loads entities, maps them to DTOs, and returns `Result.Success(...)` or `Result.Failure<T>(...)`.

#### Search handler (returns list)

```csharp
// Application/Queries/SearchGameSessionsQueryHandler.cs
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
                query.StartDateUtc, query.EndDateUtc, cancellationToken);

            var response = sessions
                .Select(s => new GameSessionSearchResponse
                {
                    Title = s.Title,
                    ScheduledAtUtc = s.ScheduledAtUtc,
                    IsFull = s.IsFull()                // domain method
                })
                .ToList();

            return Result.Success(response);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error searching game sessions");
            return Result.Failure<List<GameSessionSearchResponse>>(
                "An error occurred while searching.");
        }
    }
}
```

#### Detail handler (returns single item with navigation data)

```csharp
// Application/Queries/GetGameSessionDetailQueryHandler.cs
public class GetGameSessionDetailQueryHandler
    : IRequestHandler<GetGameSessionDetailQuery, Result<GameSessionDetailResponse>>
{
    private readonly IGameSessionRepository _repository;
    private readonly Serilog.ILogger _logger;

    public async ValueTask<Result<GameSessionDetailResponse>> Handle(
        GetGameSessionDetailQuery query,
        CancellationToken cancellationToken)
    {
        try
        {
            var session = await _repository.GetByIdAsync(query.GameSessionId, cancellationToken);

            if (session is null)
            {
                return Result.Failure<GameSessionDetailResponse>("Session does not exist.");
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
            _logger.Error(ex, "Error getting detail for session {SessionId}", query.GameSessionId);
            return Result.Failure<GameSessionDetailResponse>(
                "An error occurred while loading session details.");
        }
    }
}
```

**Key points:**
- Navigation properties (`CreatedByUser`, `Participants.User`) are eager-loaded by the repository's `GetByIdAsync` — the handler just projects them.
- Use `?.` and `??` for null-safe navigation access.
- The handler's `Result.Failure<string>` for "not found" should map to HTTP 404 by the controller.

### 5. Create the Query Validator

Validators for queries follow the same `AbstractValidator<T>` pattern as command validators. The same pipeline behaviors (`ValidationBehavior`) discover and execute them automatically.

#### Validator for search (date constraints)

```csharp
// Application/Validators/Queries/SearchGameSessionsQueryValidator.cs
public class SearchGameSessionsQueryValidator : AbstractValidator<SearchGameSessionsQuery>
{
    public SearchGameSessionsQueryValidator()
    {
        RuleFor(x => x.StartDateUtc)
            .GreaterThanOrEqualTo(DateTime.UtcNow.Date)
            .WithMessage("Start date cannot be before today.");

        RuleFor(x => x.EndDateUtc)
            .GreaterThan(x => x.StartDateUtc)
            .WithMessage("End date must be after start date.");
    }
}
```

#### Validator for detail (entity existence)

```csharp
// Application/Validators/Queries/GetGameSessionDetailQueryValidator.cs
public class GetGameSessionDetailQueryValidator : AbstractValidator<GetGameSessionDetailQuery>
{
    public GetGameSessionDetailQueryValidator(IGameSessionRepository repository)
    {
        RuleFor(x => x.GameSessionId)
            .MustAsync(async (gameSessionId, cancellationToken) =>
            {
                var session = await repository.GetByIdAsync(gameSessionId, cancellationToken);
                return session is not null;
            })
            .WithMessage("The session does not exist.");
    }
}
```

**Key points:**
- Place query validators in `Application/Validators/Queries/` (separate from `Commands/`).
- When the validator already checks existence, the handler treats null as an internal error (`?? throw` or safe dereference) — the validator ensures the entity exists before the handler runs.

### 6. Add the Controller Endpoint

Controllers use the same `IMediator.Send()` for queries as for commands. The key difference: map `Result.Failure` errors to meaningful HTTP status codes.

```csharp
// Controllers/GameSessionsController.cs
using HSoft.Boardgame.Api.Application.Queries;

[Route("api/gamesessions")]
[ApiController]
[Authorize]
public class GameSessionsController : ControllerBase
{
    private readonly IMediator _mediator;

    public GameSessionsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Search endpoint — POST with body
    [HttpPost("search")]
    public async Task<IActionResult> SearchSessions(
        [FromBody] SearchGameSessionsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);

        if (result.IsSuccess)
            return Ok(result.Value);

        return BadRequest(result.Error);        // 400 for validation failures
    }

    // Detail endpoint — GET with route parameter
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetSessionDetail(
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = new GetGameSessionDetailQuery { GameSessionId = id };

        var result = await _mediator.Send(query, cancellationToken);

        if (result.IsSuccess)
            return Ok(result.Value);

        return NotFound(result.Error);          // 404 for not-found
    }
}
```

**HTTP status code mapping for queries:**

| Scenario | Status | Pattern |
|---|---|---|
| Validation error (dates, existence) | `400 Bad Request` | `ValidationBehavior` → `GlobalExceptionHandler` |
| Not found (entity doesn't exist) | `404 Not Found` | Controller maps `Result.Failure` → `NotFound()` |
| Server error (exception) | `500 Internal Server Error` | `GlobalExceptionHandler` |
| Success | `200 OK` | `Ok(result.Value)` |

The search endpoint validates dates via the `ValidationBehavior` pipeline — invalid dates produce a structured 400 error before the handler runs.

### 7. Query registration (automatic)

No special registration is needed for queries. They use the same:
- `AddMediator(options => options.Assemblies = [typeof(SomeType).Assembly])` — discovers all `IRequestHandler` implementations including queries.
- `AddValidatorsFromAssemblyContaining<T>()` — discovers all `AbstractValidator<T>` implementations including query validators.
- `TryAddScoped(typeof(IPipelineBehavior<,>), ...)` — the same pipeline behaviors (logging, validation) apply to queries automatically.

## Difference from commands

| Aspect | Command | Query |
|---|---|---|
| Namespace | `Commands/GameSession/` | `Queries/` |
| Validator directory | `Validators/Commands/` | `Validators/Queries/` |
| Repository methods | `AddAsync`, `Update`, `Delete`, `SaveChangesAsync` | `GetByDateRangeAsync`, `GetByIdAsync` (read-only) |
| `UserId` in input | Required — used for authorization (creator check) | Not needed — `[Authorize]` attribute on controller is sufficient |
| Handler logic | Creates/updates/deletes entities, calls `SaveChangesAsync` | Loads entities, projects to DTOs — never persists |
| Controller on not-found | `BadRequest(...)` — validation should have caught it | `NotFound(...)` — entity may have been deleted between validation and handler |
| Response type | `Result<CreateGameSessionResponse>` | `Result<List<T>>` (search) or `Result<T>` (detail) |
| Pipeline behaviors | Logging + Validation | Logging + Validation (same — both apply) |

## Full file checklist for a new query endpoint

| Step | File to create/modify |
|---|---|
| 1 | Add query method to `IGameSessionRepository` (interface) |
| 2 | Implement query in `GameSessionRepository` (include navigation properties) |
| 3 | Create `Models/.../Response/QueryResponse.cs` (DTO) |
| 4 | Create `Application/Queries/QueryNameQuery.cs` (IRequest record) |
| 5 | Create `Application/Queries/QueryNameQueryHandler.cs` (handler) |
| 6 | Create `Application/Validators/Queries/QueryNameQueryValidator.cs` (validator) |
| 7 | Add endpoint to controller (GET or POST) |
