using CommunityToolkit.Mvvm.ComponentModel;
using HSoft.Boardgame.Mobile.Services;
using HSoft.Boardgame.Models.GameSession.Response;

namespace HSoft.Boardgame.Mobile.ViewModels.Game;

public partial class GameDetailViewModel : BaseViewModel
{
    private readonly IGameSessionService _gameSessionService;
    private Guid _gameSessionId;

    [ObservableProperty]
    private GameSessionDetailResponse? _detail;

    [ObservableProperty]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public GameDetailViewModel(INavigationService navigationService, IGameSessionService gameSessionService)
        : base(navigationService)
    {
        _gameSessionService = gameSessionService;
    }

    partial void OnErrorMessageChanged(string? value)
    {
        OnPropertyChanged(nameof(HasError));
    }

    public override async Task InitializeAsync()
    {
        if (_gameSessionId == Guid.Empty)
            return;

        await IsBusyFor(async () =>
        {
            var result = await _gameSessionService.GetGameSessionDetailAsync(_gameSessionId);

            if (result.IsSuccess)
            {
                Detail = result.Value;
                ErrorMessage = null;
            }
            else
            {
                Detail = null;
                ErrorMessage = result.Error;
            }
        });

        await base.InitializeAsync();
    }

    public override void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("gameId", out var id) && id is string idStr && Guid.TryParse(idStr, out var parsed))
        {
            _gameSessionId = parsed;
        }
    }
}