using HSoft.Boardgame.Mobile.ViewModels.Game;

namespace HSoft.Boardgame.Mobile.Views.Game;

public partial class GameMainView : ContentPage
{
    private readonly GameMainViewModel _viewModel;

    public GameMainView(GameMainViewModel model)
	{
        _viewModel= model;
        BindingContext = model;
        InitializeComponent();
	}

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!_viewModel.IsInitialized)
        {
            await _viewModel.InitializeAsync();
        }
    }
}