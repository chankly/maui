---
name: maui-refit-wrapped-service
description: How to create a service layer that wraps a Refit API interface with CSharpFunctionalExtensions Result<T>/Result, handling ApiException structured errors and registering in MAUI DI.
source: auto-skill
extracted_at: '2026-07-18T10:40:14.808Z'
---

# MAUI Refit Wrapped Service with CSharpFunctionalExtensions Result

## Problem

Your .NET MAUI app uses a Refit interface (`IGameSessionApi`) that returns bare `Task<T>` types. ViewModels inject it directly and only catch generic `Exception.Message`. You want a service layer that:

1. Wraps every Refit call and returns `CSharpFunctionalExtensions.Result<T>` or `Result` (void)
2. Catches specific exception types: `ApiException` (HTTP errors), `HttpRequestException` (network), and generic exceptions
3. Parses the backend's structured error response (`ApiErrorResponse` with `Code`, `Message`, `Details`) from `ApiException.Content`
4. Falls back to `"{statusCode}: {reasonPhrase}"` if the body cannot be deserialized

## Solution

### 1. Add the shared error contract to your Models project (if missing)

Create `ApiErrorResponse.cs` in the shared Models library so the service can deserialize backend errors:

```csharp
namespace HSoft.Boardgame.Models.Common;

public class ApiErrorResponse
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public List<string>? Details { get; set; }
}
```

### 2. Create the service interface

```csharp
using CSharpFunctionalExtensions;
using HSoft.Boardgame.Models.GameSession.Request;
using HSoft.Boardgame.Models.GameSession.Response;

namespace HSoft.Boardgame.Mobile.Services;

public interface IGameSessionService
{
    Task<Result<GameSessionCreatedResponse>> CreateSessionAsync(CreateGameSessionRequest request);
    Task<Result<GameSessionUpdatedResponse>> UpdateSessionAsync(Guid id, UpdateGameSessionRequest request);
    Task<Result> DeleteSessionAsync(Guid id);
    Task<Result<List<GameSessionSearchResponse>>> SearchSessionsAsync(SearchGameSessionsRequest request);
    Task<Result<GameSessionDetailResponse>> GetGameSessionDetailAsync(Guid id);
}
```

**Key design rules:**

- Valued responses → `Task<Result<T>>`
- Void responses (e.g., `Task`, `Task Delete`) → `Task<Result>` (non-generic `Result` from CSharpFunctionalExtensions)

### 3. Create the service implementation

Place in `Services/Impl/GameSessionService.cs`:

```csharp
using System.Net.Http.Json;
using System.Text.Json;
using CSharpFunctionalExtensions;
using HSoft.Boardgame.Mobile.HttpAgents;
using HSoft.Boardgame.Models.Common;
using HSoft.Boardgame.Models.GameSession.Request;
using HSoft.Boardgame.Models.GameSession.Response;
using Refit;

namespace HSoft.Boardgame.Mobile.Services.Impl;

public sealed class GameSessionService : IGameSessionService
{
    private readonly IGameSessionApi _api;

    public GameSessionService(IGameSessionApi api)
    {
        _api = api;
    }

    // ── Valued response (wrapping Task<T> from Refit) ───────────────────

    public async Task<Result<GameSessionCreatedResponse>> CreateSessionAsync(CreateGameSessionRequest request)
    {
        try
        {
            var result = await _api.CreateSession(request);
            return Result.Success(result);
        }
        catch (ApiException ex)
        {
            return Result.Failure<GameSessionCreatedResponse>(ParseError(ex));
        }
        catch (HttpRequestException ex)
        {
            return Result.Failure<GameSessionCreatedResponse>($"Network error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return Result.Failure<GameSessionCreatedResponse>(ex.Message);
        }
    }

    // ── Void response (wrapping Task from Refit) ────────────────────────

    public async Task<Result> DeleteSessionAsync(Guid id)
    {
        try
        {
            await _api.DeleteSession(id);
            return Result.Success();
        }
        catch (ApiException ex)
        {
            return Result.Failure(ParseError(ex));
        }
        catch (HttpRequestException ex)
        {
            return Result.Failure($"Network error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    // ── Repeat the try/catch/Result pattern for every other method ─────

    // ── Shared error parser ────────────────────────────────────────────

    private static string ParseError(ApiException ex)
    {
        if (!string.IsNullOrWhiteSpace(ex.Content))
        {
            try
            {
                var apiError = JsonSerializer.Deserialize<ApiErrorResponse>(
                    ex.Content,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (apiError is not null && !string.IsNullOrWhiteSpace(apiError.Message))
                    return apiError.Message;
            }
            catch
            {
                // Ignore deserialization failures; fall through below
            }
        }

        return $"{(int)ex.StatusCode}: {ex.ReasonPhrase}";
    }
}
```

### 4. Register in `MauiProgram.cs`

```csharp
builder.Services.AddScoped<IGameSessionService, GameSessionService>();
```

**Lifetime guidance:** Use `AddScoped` if the underlying Refit client is registered via `AddRefitClient` (which is scoped by default). If the Refit client is registered as transient, match that.

### 5. Consume in ViewModels

Replace the injected `IGameSessionApi` with `IGameSessionService` and unwrap the `Result`:

```csharp
// Before: direct Refit call with generic catch
var sessions = await _gameSessionApi.SearchSessions(request);

// After: unwrap Result from the service
var result = await _gameSessionService.SearchSessionsAsync(request);
if (result.IsSuccess)
{
    var sessions = result.Value;
    // use sessions...
}
else
{
    ErrorMessage = result.Error;
    // or log: Debug.WriteLine($"API failed: {result.Error}");
}
```

## Exception handling priority

| Exception | Meaning | Error string returned |
|---|---|---|
| `ApiException` | HTTP error (4xx/5xx) from the server | `apiError.Message` from structured response, or `"{statusCode}: {reasonPhrase}"` |
| `HttpRequestException` | Network failure (no connectivity, DNS, timeout) | `"Network error: {ex.Message}"` |
| `Exception` | Unexpected error | `ex.Message` |

## Backend contract expected

The service expects the ASP.NET Core backend's `GlobalExceptionHandler` to return RFC 9457 `ProblemDetails` (or a custom `ApiErrorResponse`) with at minimum a `Message` field when errors occur. This is what the `ParseError` helper deserializes.

## Key design decisions

| Decision | Rationale |
|---|---|
| Separate interface + class, not a generic wrapper | Each Refit method has a unique signature; a generic wrapper adds complexity without benefit |
| `CSharpFunctionalExtensions.Result` | Already referenced in the MAUI project and used in the backend — consistent pattern |
| Two `Result` variants (`Result<T>` / `Result`) | `Result.Success()` and `Result.Failure(error)` for void methods; avoids returning `Result<Unit>` or similar workarounds |
| `ParseError` as private static | Shared across all methods; handles both structured and unstructured error responses |
| `scoped` lifetime | Matches the Refit client's default registration in `AddRefitClient` |
