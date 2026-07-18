using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HSoft.Boardgame.Mobile.Services;
using HSoft.Boardgame.Models.GameSession.Request;

namespace HSoft.Boardgame.Mobile.ViewModels.Game
{
    public partial class GameFormViewModel : BaseViewModel
    {
        private readonly IGameSessionService _gameSessionService;

        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private string? _description;

        [ObservableProperty]
        private DateTime _scheduledDate = DateTime.Now.Date.AddDays(1);

        [ObservableProperty]
        private TimeSpan _scheduledTime = TimeSpan.FromHours(19);

        [ObservableProperty]
        private int _maxPlayers = 4;

        [ObservableProperty]
        private string? _errorMessage;

        [ObservableProperty]
        private bool _isSaving;

        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        public GameFormViewModel(INavigationService navigationService, IGameSessionService gameSessionService)
            : base(navigationService)
        {
            _gameSessionService = gameSessionService;
        }

        partial void OnErrorMessageChanged(string? value)
        {
            OnPropertyChanged(nameof(HasError));
        }

        [RelayCommand]
        private async Task CancelAsync()
        {
            await NavigationService.PopAsync();
        }

        [RelayCommand]
        private async Task SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(Title))
            {
                ErrorMessage = "Title is required.";
                return;
            }

            if (MaxPlayers < 1)
            {
                ErrorMessage = "At least 1 player is required.";
                return;
            }

            var scheduledAtUtc = ScheduledDate.Date + ScheduledTime;

            if (scheduledAtUtc.Kind == DateTimeKind.Local)
            {
                scheduledAtUtc = scheduledAtUtc.ToUniversalTime();
            }

            if (scheduledAtUtc <= DateTime.UtcNow)
            {
                ErrorMessage = "Scheduled time must be in the future.";
                return;
            }

            ErrorMessage = null;
            IsSaving = true;

            await IsBusyFor(async () =>
            {
                try
                {
                    var request = new CreateGameSessionRequest
                    {
                        Title = Title.Trim(),
                        Description = Description?.Trim(),
                        ScheduledAtUtc = scheduledAtUtc,
                        MaxPlayers = MaxPlayers
                    };

                    var result = await _gameSessionService.CreateSessionAsync(request);

                    if (result.IsSuccess)
                    {
                        await NavigationService.PopAsync();
                    }
                    else
                    {
                        ErrorMessage = result.Error;
                    }
                }
                catch (Exception ex)
                {
                    ErrorMessage = ex.Message;
                }
                finally
                {
                    IsSaving = false;
                }
            });
        }
    }
}