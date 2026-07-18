using HSoft.Boardgame.Mobile.ViewModels.Game;

namespace HSoft.Boardgame.Mobile.Views.Game;

public partial class GameDetailView : ContentPage
{
    private readonly GameDetailViewModel _viewModel;

    public GameDetailView(GameDetailViewModel model)
    {
        _viewModel = model;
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
