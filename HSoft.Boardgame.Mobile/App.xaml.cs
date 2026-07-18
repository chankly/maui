using HSoft.Boardgame.Mobile.Services;

namespace HSoft.Boardgame.Mobile
{
    public partial class App : Application
    {
        INavigationService _navigationService;
        IPreferences _preferences;

        public App(INavigationService navigationService, IPreferences preferences)
        {
            _navigationService = navigationService;
            _preferences = preferences;
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell(_navigationService, _preferences));
        }
    }
}