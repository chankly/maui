using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HSoft.Boardgame.Mobile.Infrastructure.Extensions;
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

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var authData = await TryGetFreshAuthDataAsync(cancellationToken);

        if (authData != null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authData.AccessToken);
        }

        var response = await base.SendAsync(request, cancellationToken);

        // Safety net: if the server rejects the token despite our proactive check,
        // try a one-time refresh and retry
        if (response.StatusCode == HttpStatusCode.Unauthorized && authData != null)
        {
            response.Dispose();

            var refreshed = await TryRefreshAndStoreAsync(authData.RefreshToken, cancellationToken);
            if (refreshed != null)
            {
                var retryRequest = await CloneRequestAsync(request, cancellationToken);
                retryRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);
                return await base.SendAsync(retryRequest, cancellationToken);
            }
        }

        return response;
    }

    /// <summary>
    /// Retrieves a valid auth session. If the stored access token is expired,
    /// attempts a proactive refresh using the stored refresh token.
    /// </summary>
    private async Task<AuthenticatedResponse?> TryGetFreshAuthDataAsync(CancellationToken ct)
    {
        var authData = _preferences.GetObject<AuthenticatedResponse>(Constants.PreferencesKeys.AuthenticatedUser);
        if (authData == null) return null;

        if (IsTokenExpired(authData.AccessToken))
        {
            authData = await TryRefreshAndStoreAsync(authData.RefreshToken, ct);
        }

        return authData;
    }

    /// <summary>
    /// Calls the backend refresh endpoint with the given refresh token.
    /// On success, stores the new auth response and returns it.
    /// On failure, clears stored auth and returns null.
    /// </summary>
    private async Task<AuthenticatedResponse?> TryRefreshAndStoreAsync(string refreshToken, CancellationToken ct)
    {
        try
        {
            using var refreshClient = new HttpClient
            {
                BaseAddress = new Uri(Constants.AuthKeys.ApiBaseUrl)
            };

            var response = await refreshClient.PostAsJsonAsync("/auth/refresh", new RefreshTokenRequest(refreshToken), ct);

            if (!response.IsSuccessStatusCode)
            {
                _preferences.Remove(Constants.PreferencesKeys.AuthenticatedUser);
                ApplicationState.SetUser(null!);
                return null;
            }

            var newAuth = await response.Content.ReadFromJsonAsync<AuthenticatedResponse>(cancellationToken: ct);
            if (newAuth == null)
            {
                _preferences.Remove(Constants.PreferencesKeys.AuthenticatedUser);
                ApplicationState.SetUser(null!);
                return null;
            }

            // Store without expiration wrapper — this handler manages freshness via JWT exp claim
            _preferences.SetObject(Constants.PreferencesKeys.AuthenticatedUser, newAuth);
            ApplicationState.SetUser(newAuth);
            return newAuth;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Decodes the JWT payload (base64) and checks the "exp" claim (Unix seconds)
    /// against the current UTC time.
    /// </summary>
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

            if (doc.RootElement.TryGetProperty("exp", out var expProp) && expProp.ValueKind == JsonValueKind.Number)
            {
                var expUnix = expProp.GetInt64();
                return DateTimeOffset.FromUnixTimeSeconds(expUnix) <= DateTimeOffset.UtcNow;
            }
        }
        catch
        {
            // If we can't decode, treat as expired so refresh logic kicks in
        }

        return true;
    }

    /// <summary>
    /// Clones an HttpRequestMessage so it can be retried with a new token.
    /// </summary>
    private static async Task<HttpRequestMessage> CloneRequestAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri);

        if (request.Content != null)
        {
            var contentBytes = await request.Content.ReadAsByteArrayAsync(ct);
            clone.Content = new ByteArrayContent(contentBytes);
            if (request.Content.Headers.ContentType != null)
                clone.Content.Headers.ContentType = request.Content.Headers.ContentType;
        }

        foreach (var header in request.Headers)
        {
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        return clone;
    }
}
