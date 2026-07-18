using HSoft.Boardgame.Mobile.Infrastructure.Extensions;
using HSoft.Boardgame.Mobile.Views.Game;
using HSoft.Boardgame.Models.User.Response;

namespace HSoft.Boardgame.Mobile.Services.Impl
{
    public class NavigationService : INavigationService
    {
        IPreferences _preferences;

        public NavigationService(IPreferences preferences)
        {
            _preferences = preferences;
        }

        public Task InitializeAsync()
        {
            var authenticatedUserModel = _preferences.GetObject<AuthenticatedResponse>(Constants.PreferencesKeys.AuthenticatedUser);
            if (authenticatedUserModel == null)
            {
                return NavigateToAsync("//LoginView");
            }
            else
            {
                ApplicationState.SetUser(authenticatedUserModel);
                return NavigateToAsync($"//Main/{nameof(GameMainView)}");
            }
        }

        public Task NavigateToAsync(string route, IDictionary<string, object> routeParameters = null)
        {
            var shellNavigation = new ShellNavigationState(route);

            return routeParameters != null
                ? Shell.Current.GoToAsync(shellNavigation, routeParameters)
                : Shell.Current.GoToAsync(shellNavigation);
        }

        public Task PopAsync() =>
            Shell.Current.GoToAsync("..");
    }
}
