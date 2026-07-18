---
name: mediator-migration-command
description: How to create a Mediator command and handler (using the Mediator.SourceGenerator library, not MediatR) that injects AppDbContext and applies pending EF Core migrations, then wire it up in a controller endpoint.
source: auto-skill
extracted_at: '2026-07-04T15:43:33.335Z'
---

# Mediator.SourceGenerator: Migration Command Pattern

## Problem

You're using the **Mediator.SourceGenerator** library (by martinothamar, NuGet package `Mediator.SourceGenerator`) — not the standard `MediatR` library. The interfaces and registration are different. You need a management endpoint to apply pending EF Core migrations via a Mediator command/handler pipeline, with proper error handling and logging.

## Solution

### 1. Create the Command and Response models

Place in `Application/Commands/`. The command is a `record` implementing `ICommand<TResponse>`.

```csharp
using Mediator;

public record MigrationCommand : ICommand<MigrationResponse>;

public class MigrationResponse
{
    public bool Success { get; init; }
    public List<string> AppliedMigrations { get; init; } = [];
    public string? Error { get; init; }
}
```

**Key points:**
- `ICommand<TResponse>` (from `Mediator` namespace) tells the source generator to create a handler interface.
- The source generator scans the assembly at compile time — the command and handler must be in the same assembly where `AddMediator()` is called.

### 2. Create the Handler

The handler implements `ICommandHandler<TCommand, TResponse>` and injects `AppDbContext` plus a logger.

```csharp
using Mediator;
using Microsoft.EntityFrameworkCore;

public class MigrationCommandHandler : ICommandHandler<MigrationCommand, MigrationResponse>
{
    private readonly AppDbContext _context;
    private readonly Serilog.ILogger _logger;

    public MigrationCommandHandler(AppDbContext context, Serilog.ILogger logger)
    {
        _context = context;
        _logger = logger;
    }

    public async ValueTask<MigrationResponse> Handle(MigrationCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var pending = await _context.Database.GetPendingMigrationsAsync(cancellationToken);
            var pendingList = pending.ToList();

            _logger.Information("Applying {Count} pending migration(s): {Migrations}",
                pendingList.Count, string.Join(", ", pendingList));

            await _context.Database.MigrateAsync(cancellationToken);

            return new MigrationResponse
            {
                Success = true,
                AppliedMigrations = pendingList
            };
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "An error occurred while applying migrations");

            return new MigrationResponse
            {
                Success = false,
                Error = ex.Message
            };
        }
    }
}
```

**Key points:**
- Return type is `ValueTask<TResponse>` (not `Task<TResponse>`).
- Catch exceptions and return a response object rather than letting the exception propagate — the controller decides the HTTP status code.

### 3. Wire up in the Controller

Inject `IMediator` (not `IMediatR`) and call `_mediator.Send()`.

```csharp
[ApiController]
[Route("api/[controller]")]
public class ManagementController : ControllerBase
{
    private readonly IMediator _mediator;

    public ManagementController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("migrations/apply")]
    public async Task<IActionResult> ApplyMigrations(CancellationToken cancellationToken)
    {
        var response = await _mediator.Send(new MigrationCommand(), cancellationToken);

        if (response.Success)
            return Ok(response);

        return StatusCode(500, response);
    }
}
```

### 4. Mediator registration (in your IoC setup)

```csharp
using Mediator;

public static void RegisterMediator(this IServiceCollection services)
{
    services.AddMediator(options =>
    {
        options.Namespace = "Your.Application.Namespace";
        options.ServiceLifetime = ServiceLifetime.Scoped;
        options.Assemblies = [typeof(ApplicationServiceExtensions).Assembly];
        options.PipelineBehaviors = [typeof(LoggingBehavior<,>), typeof(ValidationBehavior<,>)];
    });
}
```

**Key points:**
- `options.Assemblies` must include the assembly containing your commands/handlers so the source generator finds them.
- The source generator produces `IMediator` at compile time — no runtime reflection.

## Alternative: returning `CSharpFunctionalExtensions.Result<T>`

Instead of a custom response object, you can return `Result<T>` from the `CSharpFunctionalExtensions` package. This is useful when the handler's outcome is binary (success/failure) and you want to leverage the library's `.IsSuccess` / `.Error` pattern in the controller.

### Command

```csharp
using CSharpFunctionalExtensions;
using Mediator;

public record ProcessGoogleLoginCommand : ICommand<Result<UserResponse>>
{
    public required string GoogleSubjectId { get; init; }
    public required string Email { get; init; }
    public string? DisplayName { get; init; }
    public string? PhotoUrl { get; init; }
}
```

### Handler

```csharp
using CSharpFunctionalExtensions;
using Mediator;

public class ProcessGoogleLoginCommandHandler
    : ICommandHandler<ProcessGoogleLoginCommand, Result<UserResponse>>
{
    private readonly IUserRepository _userRepository;

    public async ValueTask<Result<UserResponse>> Handle(
        ProcessGoogleLoginCommand command,
        CancellationToken cancellationToken)
    {
        try
        {
            // ... business logic ...
            return Result.Success(new UserResponse { ... });
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "...");
            return Result.Failure<UserResponse>("Error message.");
        }
    }
}
```

### Controller

```csharp
var result = await _mediator.Send(command, ct);

if (result.IsSuccess)
    return Ok(result.Value);

return StatusCode(500, result.Error);
```

**Key difference from custom response object:**
- `Result<T>` wraps success/failure in a single type — no need for a `Success` bool property.
- `result.IsSuccess` / `result.Error` is a consistent pattern across all handlers.
- Must catch exceptions explicitly in the handler — `Result.Failure<T>(error)` is the failure path.
- Pipeline behaviors (logging, validation) run before the handler; only the handler's `Result` is affected.

## How it works

1. Controller receives `POST /api/management/migrations/apply`.
2. It sends `MigrationCommand` to Mediator's pipeline.
3. Pipeline runs registered behaviors (logging, validation) then the handler.
4. Handler calls `Database.GetPendingMigrationsAsync()` then `Database.MigrateAsync()`.
5. Response object returned — controller maps to `200` on success, `500` on failure.

## Key differences from standard MediatR

| Feature | MediatR | Mediator.SourceGenerator |
|---|---|---|
| Command interface | `IRequest<TResponse>` | `ICommand<TResponse>` |
| Handler interface | `IRequestHandler<T, R>` | `ICommandHandler<T, R>` |
| Sender interface | `IMediator` | `IMediator` |
| Registration | `services.AddMediatR(...)` | `services.AddMediator(...)` |
| Return type | `Task<TResponse>` | `ValueTask<TResponse>` |
| Generation | Runtime reflection | Compile-time source gen |
| Pipeline | `IPipelineBehavior<T, R>` | `IPipelineBehavior<T, R>` (same) |

## How to verify

```bash
# Build — if it compiles, the source generator found both command and handler
dotnet build

# Run the endpoint (requires a running instance and EF Core migrations configured)
curl -X POST https://localhost:5001/api/management/migrations/apply
```
