---
name: fluentvalidation-mediator-command
description: How to create a FluentValidation validator for a Mediator.SourceGenerator command and have it auto-discovered and executed via the pipeline's ValidationBehavior, with GlobalExceptionHandler returning 400 for failures.
source: auto-skill
extracted_at: '2026-07-06T14:40:00.000Z'
---

# FluentValidation + Mediator.SourceGenerator: Command Validation

## Problem

You're using **Mediator.SourceGenerator** (the martinothamar package, not MediatR) and want FluentValidation validators to run automatically in the pipeline before the handler executes. When validation fails, the endpoint should return a structured 400 error.

## Solution

### 1. Create the validator

Inherit from `AbstractValidator<T>` where `T` is your command type.

```csharp
using FluentValidation;
using Application.Commands;

namespace Application.Validators.Commands;

public class ProcessGoogleLoginCommandValidator : AbstractValidator<ProcessGoogleLoginCommand>
{
    public ProcessGoogleLoginCommandValidator()
    {
        RuleFor(x => x.GoogleSubjectId)
            .NotEmpty()
            .WithMessage("Google identifier is required.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Email is required.")
            .EmailAddress()
            .WithMessage("Email format is invalid.");
    }
}
```

**Key points:**
- The validator is a plain class — no attributes, no registration boilerplate.
- Use `NotEmpty()` which checks for null, empty string, and whitespace.
- Use `EmailAddress()` for email format validation.

### 2. Register validators in your IoC setup

In your `ApplicationServiceExtensions` (or equivalent), use `AddValidatorsFromAssemblyContaining<T>()` to scan the assembly:

```csharp
using FluentValidation;

public static void AddValidators(this IServiceCollection services)
{
    // Scans the assembly for all AbstractValidator<T> implementations
    services.AddValidatorsFromAssemblyContaining<GetSessionGameQuery>();
}
```

This registers every validator in the same assembly as `GetSessionGameQuery` into the DI container as `IValidator<T>`.

### 3. The `ValidationBehavior` pipeline behavior

The pipeline behavior (registered in `AddMediator`) resolves all `IValidator<TRequest>` instances and runs them before the handler:

```csharp
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(Serilog.ILogger logger, IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async ValueTask<TResponse> Handle(
        TRequest request,
        MessageHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_validators.Any())
            return await next(request, cancellationToken);

        var context = new ValidationContext<TRequest>(request);
        var failures = new List<ValidationFailure>();

        foreach (var validator in _validators)
        {
            var result = await validator.ValidateAsync(context, cancellationToken);
            failures.AddRange(result.Errors.Where(e => e != null));
        }

        if (failures.Any())
            throw new ValidationException(typeof(TRequest).Name, failures);

        return await next(request, cancellationToken);
    }
}
```

**Key flow:**
1. Mediator pipeline starts
2. `ValidationBehavior` resolves all `IValidator<TRequest>` from DI
3. Runs each validator against the command
4. If any failures → throws `FluentValidation.ValidationException`
5. Exception propagates to `GlobalExceptionHandler`

### 4. Handle the `ValidationException` in `GlobalExceptionHandler`

The exception handler catches the `FluentValidation.ValidationException` and returns a structured 400 response:

```csharp
private ProblemDetails BuildProblemDetails(HttpContext context, Exception exception)
{
    switch (exception)
    {
        case ValidationException validationEx:
            LogAndBuildValidationProblem(context, validationEx, problemDetails);
            break;
        // ...
    }
}

private void LogAndBuildValidationProblem(HttpContext context, ValidationException exception, ProblemDetails problemDetails)
{
    problemDetails.Status = StatusCodes.Status400BadRequest;
    problemDetails.Title = "Validation failed";

    var errors = exception.Errors
        .GroupBy(e => e.PropertyName ?? string.Empty)
        .ToDictionary(
            g => string.IsNullOrEmpty(g.Key) ? "general" : g.Key,
            g => g.Select(e => e.ErrorMessage).ToArray()
        );

    problemDetails.Extensions["errors"] = errors;
}
```

HTTP response example:
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation failed",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "errors": {
    "Email": ["Email format is invalid."],
    "GoogleSubjectId": ["Google identifier is required."]
  }
}
```

### 5. Remove inline validation from the controller

Once the validator + pipeline is in place, remove any manual validation from the controller. The controller only extracts input data and sends the command:

```csharp
// Before — inline validation in controller:
if (string.IsNullOrWhiteSpace(googleSubjectId))
    return BadRequest("...");

// After — controller trusts the pipeline:
var command = new MyCommand { GoogleSubjectId = googleSubjectId ?? string.Empty };
var result = await _mediator.Send(command, ct);
```

### 6. Register the pipeline behavior — in BOTH `AddMediator` and DI

**`options.PipelineBehaviors`** tells the **source generator** which types to include in the generated pipeline wrapper code. But the behaviors must ALSO be registered in the DI container so the generated code can resolve them at runtime.

```csharp
public static void RegisterMediator(this IServiceCollection services)
{
    services.AddMediator(options =>
    {
        options.PipelineBehaviors = [
            typeof(LoggingBehavior<,>),
            typeof(ValidationBehavior<,>)
        ];
        // other options...
    });

    // ⚠️ REQUIRED — The source generator does NOT auto-register behaviors in DI.
    // Without this, the generated pipeline skips all behaviors because
    // IEnumerable<IPipelineBehavior<TRequest, TResponse>> resolves as empty.
    services.TryAddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
    services.TryAddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
}
```

> **Why is this needed?** `options.PipelineBehaviors` only tells the compile-time source generator which generic types participate in the pipeline. At runtime, the generated `Mediator` class resolves behaviors from DI via `IServiceProvider.GetService<IEnumerable<IPipelineBehavior<TRequest, TResponse>>>()`. If the behaviors aren't registered, the enumerable is empty and the pipeline passes through directly to the handler — validators never execute.

## Full pipeline flow

```
Controller.Send(command)
  → LoggingBehavior (logs request/response duration)
  → ValidationBehavior (runs all IValidator<T>)
     → If fails → throws ValidationException → GlobalExceptionHandler → 400
     → If passes → Handler.Execute(command)
```

## Key requirements checklist

| Requirement | Implementation |
|---|---|
| Validator class | `: AbstractValidator<TCommand>` |
| Auto-discovery | `services.AddValidatorsFromAssemblyContaining<T>()` |
| Pipeline behavior | `ValidationBehavior<TRequest, TResponse>` in `options.PipelineBehaviors` AND `services.TryAddScoped(typeof(IPipelineBehavior<,>), ...)` |
| DI registration | `services.TryAddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>))` — source generator does NOT auto-register |
| Error response | `GlobalExceptionHandler` catches `ValidationException` → 400 |
| Controller | No inline validation — trust the pipeline |

## Command return type: custom response vs `Result<T>`

Mediator commands can return either a custom response class or `CSharpFunctionalExtensions.Result<T>`. The latter is the dominant pattern in this codebase because it standardizes success/failure handling across all handlers.

### Custom response class

```csharp
public record MigrationCommand : ICommand<MigrationResponse>;

public class MigrationResponse
{
    public bool Success { get; init; }
    public List<string> AppliedMigrations { get; init; } = [];
    public string? Error { get; init; }
}
```

### `Result<T>` from CSharpFunctionalExtensions

```csharp
using CSharpFunctionalExtensions;
using Mediator;

public record CreateGameSessionCommand : IRequest<Result<CreateGameSessionResponse>>;

public class CreateGameSessionResponse
{
    public Guid Id { get; init; }
}
```

**The `Result<T>` pattern is used across all feature commands** (CreateGameSession, UpdateGameSession, DeleteGameSession, ProcessGoogleLogin, UpdateDisplayName). It provides a consistent way for the controller to check outcome:

```csharp
// Handler: wraps logic in try/catch, returns Result.Success() or Result.Failure<T>("error")
public async ValueTask<Result<CreateGameSessionResponse>> Handle(
    CreateGameSessionCommand command, CancellationToken ct)
{
    try
    {
        // ... business logic ...
        return Result.Success(new CreateGameSessionResponse { Id = session.Id });
    }
    catch (DomainException ex)
    {
        return Result.Failure<CreateGameSessionResponse>(ex.Message);
    }
    catch (Exception ex)
    {
        _logger.Error(ex, "...");
        return Result.Failure<CreateGameSessionResponse>("Generic error message.");
    }
}

// Controller: single pattern for every endpoint
var result = await _mediator.Send(command, ct);

if (result.IsSuccess)
    return Ok(result.Value);        // or CreatedAtAction, NoContent, etc.

return BadRequest(result.Error);    // or StatusCode(500, result.Error)
```

**Key points:**
- `Result.Failure<T>(error)` replaces the `if (null) return null` pattern — the controller always gets a valid `Result<T>` to inspect.
- `Result.Success(value)` returns a typed success.
- Domain exceptions (`DomainException`) are caught first so business-rule violations get a clean error message (not wrapped in "Ocurrió un error...").
- For delete operations with no response data, use `IRequest<Result>` (non-generic) and `Result.Success()`:

---

## Async business-rule validation with `MustAsync`

Some validation rules depend on database state (e.g., "the entity exists", "MaxPlayers >= current participants"). Inject a repository into the validator and use `MustAsync`.

### Validator with injected repository

```csharp
using FluentValidation;
using Application.Commands;
using Application.Repositories;

public class UpdateGameSessionCommandValidator : AbstractValidator<UpdateGameSessionCommand>
{
    public UpdateGameSessionCommandValidator(IGameSessionRepository repository)
    {
        // Existence check — MustAsync loads the entity
        RuleFor(x => x.GameSessionId)
            .MustAsync(async (gameSessionId, cancellationToken) =>
            {
                var session = await repository.GetByIdAsync(gameSessionId, cancellationToken);
                return session is not null;
            })
            .WithMessage("The session does not exist.");

        // Business rule — validate against loaded entity state
        RuleFor(x => x.MaxPlayers)
            .GreaterThan(0)
            .WithMessage("MaxPlayers must be greater than zero.")
            .MustAsync(async (command, maxPlayers, cancellationToken) =>
            {
                var session = await repository.GetByIdAsync(command.GameSessionId, cancellationToken);
                return session is null || maxPlayers >= session.Participants.Count;
            })
            .WithMessage("Cannot reduce capacity below current participant count.");
    }
}
```

**How `MustAsync` overloads work:**

| Overload | Use case |
|---|---|
| `MustAsync((TProperty, CancellationToken) => ...)` | The rule depends only on the property value |
| `MustAsync((TCommand, TProperty, CancellationToken) => ...)` | The rule needs other properties of the command (e.g., `GameSessionId` to load the entity) |

**Key points:**
- The validator is auto-discovered by `AddValidatorsFromAssemblyContaining<>()` just like any other validator — no special registration needed.
- The injected repository is resolved from DI by the `ValidationBehavior` when it creates the validator.
- `MustAsync` runs inside the `ValidationBehavior` pipeline, before the handler.
- Avoid multiple DB round-trips per rule when possible (each `MustAsync` independently loads the entity). For compound validation, add multiple rules — the performance cost is usually negligible.

### Moving existence/business-rule validation from handler to validator

The standard layered architecture guide (QWEN.md §38) places entity-existence checks in the handler. However, when the user explicitly requests them in the validator:

**Validator** — check existence and business rules that depend on loaded entity state:
```csharp
RuleFor(x => x.GameSessionId)
    .MustAsync(async (id, ct) => (await repo.GetByIdAsync(id, ct)) is not null)
    .WithMessage("Session does not exist.");

RuleFor(x => x.MaxPlayers)
    .MustAsync(async (cmd, value, ct) =>
    {
        var session = await repo.GetByIdAsync(cmd.GameSessionId, ct);
        return session is null || value >= session.Participants.Count;
    })
    .WithMessage("...");
```

**Handler** — the entity load is still needed for mutation:
```csharp
var session = await _repository.GetByIdAsync(command.GameSessionId, ct)
    ?? throw new InvalidOperationException("Session not found.");

session.Update(/* ... */);
```

The handler's `?? throw` is a safety net only — the validator should have already caught null. The `GlobalExceptionHandler` maps runtime exceptions to 500, while the validator produces a clean `400` with structured error details.

---

## Two-level validation: FluentValidationFilter (request models) + ValidationBehavior (commands)

The project implements **two independent validation levels** — both using FluentValidation, but triggered at different points in the request lifecycle.

### Level 1: `FluentValidationFilter` — validates `[FromBody]` request models

An `IAsyncActionFilter` registered globally on controllers validates every action argument before it reaches the Mediator pipeline. This catches model-format errors (missing fields, invalid email format) before any command is created.

```csharp
public sealed class FluentValidationFilter(
    IServiceProvider serviceProvider,
    ProblemDetailsFactory problemDetailsFactory) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        if (context.ActionArguments.Count == 0)
        {
            await next();
            return;
        }

        foreach (var arg in context.ActionArguments.Values)
        {
            if (arg is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(arg.GetType());
            var validator = serviceProvider.GetService(validatorType) as IValidator;

            if (validator is null) continue;

            var validationContext = new ValidationContext<object>(arg);
            var validationResult = await validator.ValidateAsync(validationContext);

            if (!validationResult.IsValid)
            {
                context.Result = CreateValidationProblemDetails(
                    context.HttpContext, validationResult.Errors);
                return;
            }
        }

        await next();
    }

    private IActionResult CreateValidationProblemDetails(
        HttpContext httpContext,
        IEnumerable<ValidationFailure> errors)
    {
        var modelState = new ModelStateDictionary();

        foreach (var failure in errors)
            modelState.AddModelError(
                string.IsNullOrEmpty(failure.PropertyName) ? "general" : failure.PropertyName,
                failure.ErrorMessage);

        var problemDetails = problemDetailsFactory.CreateValidationProblemDetails(
            httpContext, modelState,
            statusCode: StatusCodes.Status400BadRequest,
            title: "Validation failed",
            detail: "One or more validation errors occurred.",
            type: "https://tools.ietf.org/html/rfc9110#section-15.5.1");

        return new ObjectResult(problemDetails)
        {
            StatusCode = StatusCodes.Status400BadRequest
        };
    }
}
```

**Registration in Program.cs:**

```csharp
services.AddControllers(opt =>
{
    var policy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    opt.Filters.Add(new AuthorizeFilter(policy));    // global auth
    opt.Filters.Add(typeof(FluentValidationFilter)); // global model validation
});
```

**Validator placement:** Request model validators go in `Application/Validators/Request/`:

```csharp
// Application/Validators/Request/CreateGameSessionRequestValidator.cs
public class CreateGameSessionRequestValidator : AbstractValidator<CreateGameSessionRequest>
{
    public CreateGameSessionRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200).WithMessage("Max 200 characters.");

        RuleFor(x => x.ScheduledAtUtc)
            .GreaterThan(DateTime.UtcNow).WithMessage("Must be in the future.");

        RuleFor(x => x.MaxPlayers)
            .GreaterThan(0).WithMessage("Must be greater than 0.");
    }
}
```

### Level 2: `ValidationBehavior` — validates Mediator commands

As detailed in the main body of this skill, command validators in `Application/Validators/Commands/` are executed by the pipeline's `ValidationBehavior` before the handler runs.

### Why two levels?

| Concern | Validated by | When | Example |
|---|---|---|---|
| Format / syntax | Request validator + FluentValidationFilter | Before command creation | "Title is required", "Email format invalid" |
| Business rules + existence | Command validator + ValidationBehavior | In the Mediator pipeline | "Session does not exist", "User is not the creator" |

**This separation means:**
- The controller receives clean, validated input — no need for inline `if` checks.
- The command validator is the right place for DB-dependent checks (`MustAsync` with injected repository).
- The handler focuses on orchestration, not validation.
- The `FluentValidationFilter` and `ValidationBehavior` are independent — each produces a 400, but through different mechanisms (filter returns `ObjectResult`, pipeline throws `ValidationException` → `GlobalExceptionHandler`).

### When the request model and command both have validators

When a POST endpoint receives a `[FromBody]` model, you often have:

1. **Request model** (`CreateGameSessionRequest`) — the HTTP DTO.
2. **Command** (`CreateGameSessionCommand`) — the Mediator message.

Both can have validators. The **request model validator** catches format errors early (before Mediator). The **command validator** handles business rules that depend on DB state. The controller maps request → command:

```csharp
[HttpPost]
public async Task<IActionResult> CreateSession(
    [FromBody] CreateGameSessionRequest request, CancellationToken ct)
{
    var command = new CreateGameSessionCommand
    {
        UserId = User.GetUserId(),
        Title = request.Title,
        // ...
    };

    var result = await _mediator.Send(command, ct);
    // ...
}
```

Both validators register automatically via `AddValidatorsFromAssemblyContaining<T>()` — no separate registration needed.

