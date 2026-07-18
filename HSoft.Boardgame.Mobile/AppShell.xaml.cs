using HSoft.Boardgame.Mobile.Services;
using HSoft.Boardgame.Mobile.Views.Game;

namespace HSoft.Boardgame.Mobile
{
    public partial class AppShell : Shell
    {
        private readonly INavigationService _navigationService;
        private readonly IPreferences _preferences;

        public AppShell(INavigationService navigationService, IPreferences preferences)
        {
            _navigationService = navigationService;
            _preferences = preferences;

            InitializeComponent();
            Routing.RegisterRoute(nameof(GameFormView), typeof(GameFormView));
            Routing.RegisterRoute(nameof(GameDetailView), typeof(GameDetailView));
        }

        protected override async void OnHandlerChanged()
        {

            if (Handler is not null)
            {
                await _navigationService.InitializeAsync();
            }
        }

        private void MenuFlyoutItem_Clicked(object sender, EventArgs e)
        {
            _preferences.Remove(Constants.PreferencesKeys.AuthenticatedUser);
            ApplicationState.SetUser(null);
            _navigationService.NavigateToAsync("//LoginView");
        }
    }
}
