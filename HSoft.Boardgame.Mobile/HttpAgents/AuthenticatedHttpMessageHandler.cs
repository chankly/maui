using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HSoft.Boardgame.Mobile.Infrastructure.Extensions;
using HSoft.Boardgame.Mobile.Services;
using HSoft.Boardgame.Models.RefreshToken.Request;
using HSoft.Boardgame.Models.User.Response;

namespace HSoft.Boardgame.Mobile.HttpAgents;

public sealed class AuthenticatedHttpMessageHandler : DelegatingHandler
{
    private static readonly SemaphoreSlim RefreshLock = new(1, 1);

    // Refrescamos el token unos minutos antes de que expire realmente
    private static readonly TimeSpan TokenExpirationSkew = TimeSpan.FromMinutes(2);

    private readonly IPreferences _preferences;
    private readonly IAuthService _authService;

    public AuthenticatedHttpMessageHandler(
        IPreferences preferences,
        IAuthService authService)
    {
        _preferences = preferences;
        _authService = authService;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var authData = await TryGetFreshAuthDataAsync(cancellationToken);

        if (authData != null)
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", authData.AccessToken);
        }

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            await _authService.LogoutAsync();
        }

        return response;
    }

    private async Task<AuthenticatedResponse?> TryGetFreshAuthDataAsync(
        CancellationToken cancellationToken)
    {
        var authData = _preferences.GetObject<AuthenticatedResponse>(
            Constants.PreferencesKeys.AuthenticatedUser);

        if (authData == null)
            return null;

        if (!IsTokenExpired(authData.AccessToken))
            return authData;

        return await TryRefreshAndStoreAsync(
            authData.RefreshToken,
            cancellationToken);
    }

    private async Task<AuthenticatedResponse?> TryRefreshAndStoreAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        await RefreshLock.WaitAsync(cancellationToken);

        try
        {
            // Mientras esperábamos, otra petición podría haber refrescado el token.
            var current = _preferences.GetObject<AuthenticatedResponse>(
                Constants.PreferencesKeys.AuthenticatedUser);

            if (current != null && !IsTokenExpired(current.AccessToken))
            {
                return current;
            }

            using var refreshClient = new HttpClient
            {
                BaseAddress = new Uri(Constants.AuthKeys.ApiBaseUrl)
            };

            var response = await refreshClient.PostAsJsonAsync(
                "/auth/refresh",
                new RefreshTokenRequest(refreshToken),
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var newAuth = await response.Content.ReadFromJsonAsync<AuthenticatedResponse>(
                cancellationToken: cancellationToken);

            if (newAuth == null)
            {
                return null;
            }

            _preferences.SetObject(
                Constants.PreferencesKeys.AuthenticatedUser,
                newAuth);

            ApplicationState.SetUser(newAuth);

            return newAuth;
        }
        catch
        {
            return null;
        }
        finally
        {
            RefreshLock.Release();
        }
    }

    private static bool IsTokenExpired(string accessToken)
    {
        try
        {
            var parts = accessToken.Split('.');

            if (parts.Length < 2)
                return true;

            var payload = parts[1];

            switch (payload.Length % 4)
            {
                case 2:
                    payload += "==";
                    break;

                case 3:
                    payload += "=";
                    break;
            }

            var jsonBytes = Convert.FromBase64String(payload);

            using var document = JsonDocument.Parse(jsonBytes);

            if (document.RootElement.TryGetProperty("exp", out var exp) &&
                exp.ValueKind == JsonValueKind.Number)
            {
                var expiration =
                    DateTimeOffset.FromUnixTimeSeconds(exp.GetInt64());

                return expiration <= DateTimeOffset.UtcNow.Add(TokenExpirationSkew);
            }
        }
        catch
        {
            // Si no podemos interpretar el token, lo tratamos como expirado.
        }

        return true;
    }
}