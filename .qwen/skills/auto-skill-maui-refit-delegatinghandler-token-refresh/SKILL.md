---
name: maui-refit-delegatinghandler-token-refresh
description: How to create a DelegatingHandler for .NET MAUI that injects a Bearer token from IPreferences, decodes the JWT exp claim to proactively refresh expired tokens, and retries on 401 as a safety net.
source: auto-skill
extracted_at: '2026-07-07T10:17:45.646Z'
---

# MAUI Refit DelegatingHandler with JWT Token Refresh

## Problem

Your .NET MAUI app uses Refit to call an authenticated ASP.NET Core API. You need a `DelegatingHandler` that:

1. Reads the stored `AuthenticatedResponse` (access token + refresh token) from `IPreferences`
2. Decodes the JWT `exp` claim to check if the access token has expired
3. If expired, proactively calls `POST /auth/refresh` with the refresh token to get a new pair
4. Injects `Authorization: Bearer <access_token>` on every outgoing request
5. Retries the original request once if the server still returns 401 (safety net)

## Solution

### 1. The DelegatingHandler

Place this in your `HttpAgents` folder (or wherever your Refit interfaces live):

```csharp
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HSoft.Boardgame.Mobile.Infrastructure.Extensions;  // SetObject, GetObject extension methods
using HSoft.Boardgame.Models.RefreshToken.Request;
using HSoft.Boardgame.Models.User.Response;

namespace HSoft.Boardgame.Mobile.HttpAgents;

public class AuthenticatedHttpMessageHandler : DelegatingHandler
{
    private readonly IPreferences _preferences;

    public AuthenticatedHttpMessageHandler(IPreferences preferences)
    {
        _preferences = preferences;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // 1. Proactive refresh if token is expired
        var authData = await TryGetFreshAuthDataAsync(cancellationToken);

        // 2. Inject Bearer header
        if (authData != null)
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", authData.AccessToken);

        var response = await base.SendAsync(request, cancellationToken);

        // 3. Safety net: 401 → refresh once and retry
        if (response.StatusCode == HttpStatusCode.Unauthorized && authData != null)
        {
            response.Dispose();

            var refreshed = await TryRefreshAndStoreAsync(authData.RefreshToken, cancellationToken);
            if (refreshed != null)
            {
                var retry = await CloneRequestAsync(request, cancellationToken);
                retry.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);
                return await base.SendAsync(retry, cancellationToken);
            }
        }

        return response;
    }

    // ── Helpers ──────────────────────────────────────────────────────────

    // Returns valid auth data: reads stored, checks JWT exp, refreshes if needed
    private async Task<AuthenticatedResponse?> TryGetFreshAuthDataAsync(CancellationToken ct)
    {
        var rawJson = _preferences.Get<string>(Constants.PreferencesKeys.AuthenticatedUser, null);
        if (rawJson == null) return null;

        var authData = DeserializeAuthData(rawJson);
        if (authData == null) return null;

        if (IsTokenExpired(authData.AccessToken))
            authData = await TryRefreshAndStoreAsync(authData.RefreshToken, ct);

        return authData;
    }

    // Calls POST /auth/refresh, stores new response on success, clears on failure
    private async Task<AuthenticatedResponse?> TryRefreshAndStoreAsync(
        string refreshToken, CancellationToken ct)
    {
        try
        {
            using var refreshClient = new HttpClient
            {
                BaseAddress = new Uri(Constants.AuthKeys.ApiBaseUrl)
            };

            var response = await refreshClient.PostAsJsonAsync(
                "/auth/refresh",
                new RefreshTokenRequest(refreshToken),
                ct);

            if (!response.IsSuccessStatusCode)
            {
                ClearAuth();
                return null;
            }

            var newAuth = await response.Content
                .ReadFromJsonAsync<AuthenticatedResponse>(cancellationToken: ct);

            if (newAuth == null)
            {
                ClearAuth();
                return null;
            }

            // Store plain JSON (no expiration wrapper — handler manages freshness via JWT)
            _preferences.SetObject(Constants.PreferencesKeys.AuthenticatedUser, newAuth);
            ApplicationState.SetUser(newAuth);
            return newAuth;
        }
        catch
        {
            return null;
        }
    }

    // Handles both ExpirableValue<T> wrapper (from SetWithExpiration) and plain JSON
    private static AuthenticatedResponse? DeserializeAuthData(string rawJson)
    {
        // Try wrapper format first: { "Value": { ... }, "ExpirationDate": "..." }
        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            if (doc.RootElement.TryGetProperty("Value", out var valueProp))
                return JsonSerializer.Deserialize<AuthenticatedResponse>(valueProp.GetRawText());
        }
        catch { /* fall through */ }

        // Fallback: plain JSON
        try
        {
            return JsonSerializer.Deserialize<AuthenticatedResponse>(rawJson);
        }
        catch
        {
            return null;
        }
    }

    // Decodes JWT payload (base64) and checks the "exp" Unix-timestamp claim
    private static bool IsTokenExpired(string accessToken)
    {
        try
        {
            var parts = accessToken.Split('.');
            if (parts.Length < 2) return true;

            var payload = parts[1];
            var mod = payload.Length % 4;
            var padded = mod switch
            {
                2 => payload + "==",
                3 => payload + "=",
                _ => payload
            };

            var jsonBytes = Convert.FromBase64String(padded);
            using var doc = JsonDocument.Parse(jsonBytes);

            if (doc.RootElement.TryGetProperty("exp", out var expProp)
                && expProp.ValueKind == JsonValueKind.Number)
            {
                var expUnix = expProp.GetInt64();
                return DateTimeOffset.FromUnixTimeSeconds(expUnix) <= DateTimeOffset.UtcNow;
            }
        }
        catch
        {
            // Treat as expired so refresh logic kicks in
        }

        return true;
    }

    // Clones HttpRequestMessage so it can be retried with a new token
    private static async Task<HttpRequestMessage> CloneRequestAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri);

        if (request.Content != null)
        {
            var bytes = await request.Content.ReadAsByteArrayAsync(ct);
            clone.Content = new ByteArrayContent(bytes);
            if (request.Content.Headers.ContentType != null)
                clone.Content.Headers.ContentType = request.Content.Headers.ContentType;
        }

        foreach (var header in request.Headers)
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);

        return clone;
    }

    private void ClearAuth()
    {
        _preferences.Remove(Constants.PreferencesKeys.AuthenticatedUser);
        ApplicationState.SetUser(null!);
    }
}
```

### 2. Wire it up in DI (MauiProgram.cs)

```csharp
// Register the handler as a transient service
builder.Services.AddTransient<AuthenticatedHttpMessageHandler>();

// Register the Refit client with the handler in its pipeline
builder.Services
    .AddRefitClient<IGameSessionApi>()
    .ConfigureHttpClient(c => c.BaseAddress = new Uri(Constants.AuthKeys.ApiBaseUrl))
    .AddHttpMessageHandler<AuthenticatedHttpMessageHandler>();
```

### 3. Storage contract assumptions

The handler reads from `IPreferences` using the key `Constants.PreferencesKeys.AuthenticatedUser`. The data may be stored in one of two formats:

| Format | Written by | Structure |
|---|---|---|
| `ExpirableValue<T>` wrapper | `AuthService` via `SetWithExpiration` | `{ "Value": { ... }, "ExpirationDate": "..." }` |
| Plain JSON | This handler after a refresh call | `{ "AccessToken": "...", "RefreshToken": "...", ... }` |

The `DeserializeAuthData` helper handles both transparently.

### 4. Backend contract expected

The handler calls `POST /auth/refresh` with body `{ "refreshToken": "..." }` and expects:

- **200 OK** → `AuthenticatedResponse` JSON
- **Any non-200** → auth cleared, subsequent requests will be unauthenticated

## Key design decisions

| Decision | Rationale |
|---|---|
| JWT `exp` decoded client-side | Avoids an extra network call just to check expiry — proactive refresh instead of reactive |
| Separate `HttpClient` for refresh | Avoids infinite recursion (the refresh call must NOT go through this handler's pipeline) |
| Two-phase retry (proactive + reactive) | Proactive catches most cases; reactive 401-retry catches edge cases (revoked token, clock skew) |
| Plain JSON storage after refresh | `SetWithExpiration` uses a private wrapper type — not deserializable from another class. Using `SetObject` (no wrapper) after refresh keeps things simple |
| `DeserializeAuthData` handles both formats | Smooths the transition between `AuthService`'s initial `SetWithExpiration` and the handler's `SetObject` |
