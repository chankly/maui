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
            var accessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJmNzM3YjQ3Zi04MGUzLTQ5ZWMtOTcwNy1lNzAwNWMxY2E2NjIiLCJlbWFpbCI6ImhldmlhaW5jb2duaXRvQGdtYWlsLmNvbSIsImp0aSI6IjIwMzg4NGEyLWM4MGYtNDJmMS04MWYzLTViNDFiMjhlZDFhYSIsImV4cCI6MTc4NDI5OTYyOSwiaXNzIjoiSFNvZnQuQm9hcmRnYW1lLkFwaSIsImF1ZCI6IkhTb2Z0LkJvYXJkZ2FtZS5Nb2JpbGUifQ.Mfxap7rMKy0HHBGNkSQA73cSi9Lwi8WdZuSf_3sgxuk";
            var refreshToken = "Hy2wCcL65qw9SZoImESb2+SLWiRto5Ux527O2VPUIFLvBF2AHLz0Y5x23ZQcjUajHihm8a+puDyu0kg8D00VGw==";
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
