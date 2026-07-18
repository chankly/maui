using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HSoft.Boardgame.Mobile.Services;
using HSoft.Boardgame.Mobile.Views.Game;
using System.Windows.Input;

namespace HSoft.Boardgame.Mobile.ViewModels
{
    public partial class LoginViewModel : BaseViewModel
    {
        IAuthService _authService;

        [ObservableProperty]
        private string _error;

        public LoginViewModel(INavigationService navigationService, IAuthService authService) : base(navigationService)
        {
            _authService = authService;
        }

        public ICommand LoginCommand => new RelayCommand(async () =>
        {
            try
            {
                var result = await _authService.LoginWithGoogleAsync();
                if(result== null)
                {
                    Error = "Login failed. Please try again.";
                    return;
                }
                else
                {
                    ApplicationState.SetUser(result);
                    await NavigationService.NavigateToAsync($"//Main/{nameof(GameMainView)}");
                }
            }
            catch (Exception ex)
            {
                Error = ex.Message;
            }            
        });
    }
}
