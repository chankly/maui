using HSoft.Boardgame.Mobile.ViewModels.Game;

namespace HSoft.Boardgame.Mobile.Views.Game;

public partial class GameFormView : ContentPage
{
	public GameFormView(GameFormViewModel model)
    {
        BindingContext = model;
        InitializeComponent();
	}
}