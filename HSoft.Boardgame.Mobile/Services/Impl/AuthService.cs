

using HSoft.Boardgame.Mobile.Infrastructure.Extensions;
using HSoft.Boardgame.Models.User.Response;

namespace HSoft.Boardgame.Mobile.Services.Impl
{
    public sealed class AuthService : IAuthService
    {
        private readonly IPreferences _preferences;
        private readonly INavigationService _navigationService;

        public AuthService(IPreferences preferences, INavigationService navigationService)
        {
            _preferences = preferences;
            _navigationService = navigationService;
        }

        public async Task<AuthenticatedResponse> LoginWithGoogleAsync(CancellationToken cancellationToken = default)
        {
            var webResult = await LaunchAuthenticator();

            if (webResult == null)
            {
                return null;
            }

            var response = CreateAuthenticatedResponse(webResult);
            if (response == null)
            {
                return null;
            }

            _preferences.SetObject(Constants.PreferencesKeys.AuthenticatedUser, response);
            return response;
        }

        public Task LogoutAsync()
        {
            _preferences.Remove(Constants.PreferencesKeys.AuthenticatedUser);
            ApplicationState.SetUser(null);
            return _navigationService.NavigateToAsync("//LoginView");
        }

        private async Task<WebAuthenticatorResult> LaunchAuthenticator()
        {
            var loginUrl = $"{Constants.AuthKeys.GoogleLoginEndpoint}?callbackUri={Uri.EscapeDataString(Constants.AuthKeys.CallbackUri)}";
            var callbackUri = new Uri(Constants.AuthKeys.CallbackUri);

            WebAuthenticatorResult webResult;
            try
            {
                webResult = await WebAuthenticator.Default.AuthenticateAsync(
                    new WebAuthenticatorOptions
                    {
                        Url = new Uri(loginUrl),
                        CallbackUrl = callbackUri
                    });

                return webResult;
            }
            catch (TaskCanceledException)
            {
                return null;
            }
            catch (Exception ex)
            {
                return null;
            }
        }
    
        private AuthenticatedResponse CreateAuthenticatedResponse(WebAuthenticatorResult webResult)
        {
            if (webResult.Properties.TryGetValue("error", out var error))
            {
                webResult.Properties.TryGetValue("errorDescription", out var errorDescription);

                return null;
            }

            webResult.Properties.TryGetValue("accessToken", out var accessToken);
            webResult.Properties.TryGetValue("refreshToken", out var refreshToken);
            webResult.Properties.TryGetValue("expiresIn", out var expiresInRaw);
            webResult.Properties.TryGetValue("userId", out var userId);
            webResult.Properties.TryGetValue("email", out var email);
            webResult.Properties.TryGetValue("name", out var name);
            webResult.Properties.TryGetValue("isNew", out var isNewRaw);
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return null;
            }
            var expiresIn = 0;
            if (!string.IsNullOrWhiteSpace(expiresInRaw))
            {
                int.TryParse(expiresInRaw, out expiresIn);
            }
            if (!bool.TryParse(isNewRaw, out var isNew))
            {
                return null;
            }
            return new AuthenticatedResponse(accessToken, refreshToken, expiresIn, new UserResponse(Guid.Parse(userId), email, name, isNew));
        }
    }
}