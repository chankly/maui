using HSoft.Boardgame.Mobile.ViewModels;

namespace HSoft.Boardgame.Mobile.Views;

public partial class LoginView : ContentPage
{
	public LoginView(LoginViewModel model)
	{
		BindingContext = model;
		InitializeComponent();
	}
}