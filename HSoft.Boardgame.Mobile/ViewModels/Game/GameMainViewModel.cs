using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HSoft.Boardgame.Mobile.Infrastructure.Converters;
using HSoft.Boardgame.Mobile.Services;
using HSoft.Boardgame.Mobile.Views.Game;
using HSoft.Boardgame.Models.GameSession.Request;
using HSoft.Boardgame.Models.GameSession.Response;
using System.Collections.Generic;
using System.Collections.ObjectModel;


namespace HSoft.Boardgame.Mobile.ViewModels.Game
{
    public partial class GameMainViewModel : BaseViewModel
    {
        private readonly IGameSessionService _gameSessionService;
        private List<GameSessionSearchResponse>? _currentMonthSessions;

        [ObservableProperty]
        private DateTime _displayDate = DateTime.Now;

        [ObservableProperty]
        private DateTime? _selectedDate;

        [ObservableProperty]
        private ObservableCollection<GameSessionSearchResponse> _selectedDaySessions = new();

        [ObservableProperty]
        private int _monthSessionCount;

        public GameMainViewModel(INavigationService navigationService, IGameSessionService gameSessionService)
            : base(navigationService)
        {
            _gameSessionService = gameSessionService;
        }

        [RelayCommand]
        private async Task NavigateToCreateSessionAsync()
        {
            await NavigationService.NavigateToAsync(nameof(GameFormView));
        }

        [RelayCommand]
        private async Task NavigateToDetailAsync(Guid gameSessionId)
        {
            await NavigationService.NavigateToAsync(nameof(GameDetailView), new Dictionary<string, object>
            {
                { "gameId", gameSessionId.ToString() }
            });
        }

        public override async Task InitializeAsync()
        {
            await LoadSessionsForMonth(DisplayDate);
            await base.InitializeAsync();
        }

        /// <summary>
        /// Called by the source generator when <see cref="SelectedDate"/> changes.
        /// Updates the list of sessions shown for the selected day.
        /// </summary>
        partial void OnSelectedDateChanged(DateTime? value)
        {
            if (value.HasValue && _currentMonthSessions != null)
            {
                var selectedLocal = value.Value.Date;
                var daySessions = _currentMonthSessions
                    .Where(s => s.ScheduledAtUtc.ToLocalTime().Date == selectedLocal)
                    .ToList();

                SelectedDaySessions = new ObservableCollection<GameSessionSearchResponse>(daySessions);
            }
            else
            {
                SelectedDaySessions.Clear();
            }
        }

        /// <summary>
        /// Called by the source generator when <see cref="DisplayDate"/> changes
        /// (e.g. the user swipes to a different month on the calendar).
        /// Loads sessions for the new month range.
        /// </summary>
        partial void OnDisplayDateChanged(DateTime value)
        {
            _ = LoadSessionsForMonth(value);
        }

        private async Task LoadSessionsForMonth(DateTime monthDate)
        {
            var today = DateTime.UtcNow;
            var startUtc = new DateTime(monthDate.Year, monthDate.Month, today.Day, 0, 0, 0, DateTimeKind.Utc);
            var endUtc = startUtc.AddMonths(1).AddDays(-1).AddHours(23).AddMinutes(59).AddSeconds(59);

            await IsBusyFor(async () =>
            {
                var request = new SearchGameSessionsRequest
                {
                    StartDateUtc = startUtc,
                    EndDateUtc = endUtc
                };

                var result = await _gameSessionService.SearchSessionsAsync(request);
                if (result.IsSuccess)
                {
                    var sessions = result.Value;
                    _currentMonthSessions = sessions;
                    MonthSessionCount = sessions.Count;

                    // Populate the static set used by the calendar's cell template badge converter
                    DateHasSessionsConverter.DatesWithSessions.Clear();
                    foreach (var session in sessions)
                    {
                        DateHasSessionsConverter.DatesWithSessions.Add(session.ScheduledAtUtc.ToLocalTime().Date);
                    }

                    // Re-filter selected day list if a date is currently selected
                    if (SelectedDate.HasValue)
                    {
                        OnSelectedDateChanged(SelectedDate);
                    }
                }
                else
                {
                    // Error loading sessions — log or surface as needed
                    System.Diagnostics.Debug.WriteLine($"Failed to load sessions: {result.Error}");
                }
            });
        }
    }
}