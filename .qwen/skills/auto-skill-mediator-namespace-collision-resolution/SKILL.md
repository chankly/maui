---
name: mediator-namespace-collision-resolution
description: How to fix CS0234 namespace collision errors when organizing Mediator.SourceGenerator commands into sub-folders whose names shadow domain entity class names, plus fixing cascading import errors across controllers.
source: auto-skill
extracted_at: '2026-07-05T13:52:44.649Z'
---

# Mediator.SourceGenerator: Fixing Namespace Collisions from Sub-Folder Command Organization

## Problem

You organize commands into feature sub-folders (e.g., `Commands/GameSession/`, `Commands/Authentication/`, `Commands/Migrations/`). Each file's namespace matches its folder path:

```csharp
// File: Commands/GameSession/CreateGameSessionCommandHandler.cs
namespace HSoft.Boardgame.Api.Application.Commands.GameSession;
```

When the handler tries to call a domain entity method like `GameSession.Create(...)`, the C# compiler resolves `GameSession` to the **namespace** `Commands.GameSession` (because the handler lives inside it), not to the **entity class** `Domain.Entities.GameSession`. This produces:

```
error CS0234: The type or namespace name 'Create' does not exist in the namespace
'...Application.Commands.GameSession' (are you missing an assembly reference?)
```

This error also cascades: controllers that had `using ...Application.Commands;` now fail because the commands moved to sub-namespaces.

## Root Cause

C# resolves unqualified names by looking in the current namespace first. Since the handler file is in `...Commands.GameSession`, the name `GameSession` resolves to that namespace (which contains the `CreateGameSessionCommand` etc.), NOT to the `Domain.Entities.GameSession` class.

## Solution

### Step 1: Fully qualify the domain entity reference in the handler

Inside any handler that lives in a sub-folder namespace, use the full path to the domain entity:

```csharp
// ❌ Does NOT work:
var session = GameSession.Create(/* ... */);
//  → resolves to namespace ...Commands.GameSession, not the entity

// ✅ Works:
var session = Domain.Entities.GameSession.Create(/* ... */);
```

The `Domain` root namespace resolves because the project's root namespace is `HSoft.Boardgame.Api`, and `Domain.Entities.GameSession` is a valid child path.

### Step 2: Update controller usings

Controllers that previously imported the root namespace must now import each sub-namespace separately:

```csharp
// ❌ Before (broken):
using HSoft.Boardgame.Api.Application.Commands;
//   → no longer contains types — they moved to sub-namespaces

// ✅ After:
using HSoft.Boardgame.Api.Application.Commands.Authentication;  // for AuthController
using HSoft.Boardgame.Api.Application.Commands.GameSession;     // for GameSessionsController
using HSoft.Boardgame.Api.Application.Commands.Migrations;      // for ManagementController
```

### Step 3: Ensure `using Domain.Entities` won't collide

If you add `using HSoft.Boardgame.Api.Domain.Entities;` to the handler, the name `GameSession` is still ambiguous because the sub-namespace (`...Commands.GameSession`) takes precedence over the imported type. **Don't rely on usings — always fully qualify when inside a sub-namespace that shadows a domain entity name.**

## Full example: before and after

### Handler file (`Commands/GameSession/CreateGameSessionCommandHandler.cs`)

```csharp
using CSharpFunctionalExtensions;
using Mediator;
// ❌ Avoid: using Domain.Entities;  — still collides with ~Commands.GameSession namespace

namespace HSoft.Boardgame.Api.Application.Commands.GameSession;

public class CreateGameSessionCommandHandler
    : IRequestHandler<CreateGameSessionCommand, Result<GameSessionCreatedResponse>>
{
    public async ValueTask<Result<GameSessionCreatedResponse>> Handle(
        CreateGameSessionCommand command, CancellationToken cancellationToken)
    {
        // ✅ Fully qualify — avoids namespace collision
        var session = Domain.Entities.GameSession.Create(
            Guid.NewGuid(), command.Title, command.Description,
            command.ScheduledAtUtc, command.MaxPlayers,
            command.UserId, DateTime.UtcNow);

        await _repository.AddAsync(session, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return Result.Success(new GameSessionCreatedResponse(session.Id));
    }
}
```

### Controller file

```csharp
using HSoft.Boardgame.Api.Application.Commands.GameSession;  // ✅ sub-namespace
using Mediator;

namespace HSoft.Boardgame.Api.Controllers;

[Route("api/gamesessions")]
[ApiController]
[Authorize]
public class GameSessionsController : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateSession(
        [FromBody] CreateGameSessionRequest request, CancellationToken ct)
    {
        var command = new CreateGameSessionCommand { /* ... */ };
        var result = await _mediator.Send(command, ct);
        // ...
    }
}
```

## Why this happens (and only with Mediator.SourceGenerator)

Standard `MediatR` doesn't require the command/handler to be in the same assembly namespace — it uses reflection at runtime. **Mediator.SourceGenerator** scans the assembly at **compile time** and requires commands and handlers to be in the **same assembly** as the `AddMediator()` call. This makes sub-folder organization natural... but the C# namespace resolution rule creates this collision trap.

| Library | How it finds handlers | Collision risk |
|---|---|---|
| MediatR | Runtime reflection | Low — no sub-namespace constraint |
| Mediator.SourceGenerator | Compile-time source gen | Higher — commands in sub-folders shadow same-named entities |

## Prevention

When creating a command in a sub-folder whose name matches a domain entity:

1. **Name the sub-folder differently** from any domain entity class name. Instead of `Commands/GameSession/`, use `Commands/SessionsOperations/`.

2. **OR** keep all commands in a flat `Commands/` folder (no sub-folders). The source generator only cares about the assembly — not the namespace structure.

3. **OR** use a consistent convention: always use `Domain.Entities.EntityName.Create(...)` in handlers that live in sub-namespaces.

## Checklist for fixing the full cascade

When namespace collisions appear, the following files typically need updates:

| File | Fix |
|---|---|
| `Commands/GameSession/*Handler.cs` | Fully qualify domain entity: `Domain.Entities.GameSession.Create(...)` |
| `Controllers/AuthController.cs` | Change `using ...Commands` → `using ...Commands.Authentication` |
| `Controllers/GameSessionsController.cs` | Change `using ...Commands` → `using ...Commands.GameSession` |
| `Controllers/ManagementController.cs` | Change `using ...Commands` → `using ...Commands.Migrations` |
| Any handler using `_dbContext` directly | Inject repository instead and add missing `DbSet` if needed |

## How to verify

```bash
dotnet build
# If it compiles, the namespace resolution is correct.
# The fix addresses compile-time errors only — no runtime behavior change.
```
