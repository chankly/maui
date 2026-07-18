using HSoft.Boardgame.Mobile.Infrastructure.Extensions;
using HSoft.Boardgame.Models.User.Response;

namespace HSoft.Boardgame.Mobile.Services.Mock
{
    public class AuthServiceMock : IAuthService
    {
        IPreferences _preferences;
        public AuthServiceMock(IPreferences preferences)
        {
            _preferences = preferences;
        }

        public Task LogoutAsync()
        {
            _preferences.Remove(Constants.PreferencesKeys.AuthenticatedUser);
            ApplicationState.SetUser(null);
            return Task.CompletedTask;
        }

        public Task<AuthenticatedResponse> LoginWithGoogleAsync(CancellationToken cancellationToken = default)
        {
            var accessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJmNzM3YjQ3Zi04MGUzLTQ5ZWMtOTcwNy1lNzAwNWMxY2E2NjIiLCJlbWFpbCI6ImhldmlhaW5jb2duaXRvQGdtYWlsLmNvbSIsImp0aSI6IjNlOTJiMGQ0LTlmMTQtNDU5ZS1hYTIzLTJmMThkMzRiY2RkNiIsImV4cCI6MTc4NDM5Mjk5MywiaXNzIjoiSFNvZnQuQm9hcmRnYW1lLkFwaSIsImF1ZCI6IkhTb2Z0LkJvYXJkZ2FtZS5Nb2JpbGUifQ.Zb7tfVpTlZAipm00glOI2U2JGvFqyARvaE_h-N5tZ5c";
            var refreshToken = "YZkM1p4wOyOViecl0QPPsGqIAALihGGcD+WwU5AE90gaMI7/iMCdGBEzVhJ/VxKqh1dfE26SFiDIfH9WqpHAMA==";
            var expiresIn = 3600;
            var userId = Guid.Parse("f737b47f-80e3-49ec-9707-e7005c1ca662");
            var email = "heviaincognito@gmail.com";
            var name = "chankly";
            var isNew = false;

            var response = new AuthenticatedResponse(accessToken, refreshToken, expiresIn, new UserResponse(userId, email, name, isNew));

            _preferences.SetObject(Constants.PreferencesKeys.AuthenticatedUser, response);
            return Task.FromResult(response);
        }
    }
}
