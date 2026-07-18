---
name: maui-sfcalendar-monthly-sessions
description: How to integrate Syncfusion SfCalendar in .NET MAUI to display a monthly calendar with badge dots on dates that have game sessions, populate via API, and show selected day details in a list below.
source: auto-skill
extracted_at: '2026-07-07T14:12:48.189Z'
---

# MAUI Syncfusion SfCalendar Monthly View with Session Badges

## Problem

You have a .NET MAUI app using the Syncfusion MAUI Toolkit (`Syncfusion.Maui.Toolkit` NuGet). You need a monthly calendar page that:

1. Shows a month grid where dates with game sessions have a small badge dot
2. When the user swipes to a different month, loads sessions for that month from an API
3. When the user taps a date, shows the list of sessions for that day below the calendar
4. Loads data on first appearance

## Solution

### 1. Add Syncfusion Toolkit to MauiProgram.cs

```csharp
using Syncfusion.Maui.Toolkit.Hosting;

// In CreateMauiApp():
builder
    .ConfigureSyncfusionToolkit()
    // ... other config
```

NuGet package: `Syncfusion.Maui.Toolkit` (open-source, no license key required for basic use).

### 2. Create a badge converter

This converter checks if a `DateTime` exists in a static `HashSet<DateTime>` that the ViewModel populates after each API call.

```csharp
using System.Globalization;

namespace YourApp.Infrastructure.Converters;

public class DateHasSessionsConverter : IValueConverter
{
    // Populated by the ViewModel after each successful API call
    public static readonly HashSet<DateTime> DatesWithSessions = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is DateTime date)
            return DatesWithSessions.Contains(date.Date);
        return false;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
```

### 3. ViewModel with calendar bindings and API call

Key properties:
- `DisplayDate` (two-way) — drives which month the calendar shows
- `SelectedDate` (two-way) — the tapped day
- `SelectedDaySessions` — sessions displayed below the calendar
- `MonthSessionCount` — summary label

```csharp
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using YourApp.Infrastructure.Converters;

public partial class YourCalendarViewModel : BaseViewModel
{
    private readonly IYourApiClient _apiClient;
    private List<YourSessionDto>? _currentMonthSessions;

    [ObservableProperty]
    private DateTime _displayDate = DateTime.Now;

    [ObservableProperty]
    private DateTime? _selectedDate;

    [ObservableProperty]
    private ObservableCollection<YourSessionDto> _selectedDaySessions = new();

    [ObservableProperty]
    private int _monthSessionCount;

    public YourCalendarViewModel(/* injected services */)
    {
        _apiClient = apiClient;
    }

    // Called from code-behind OnAppearing
    public override async Task InitializeAsync()
    {
        await LoadSessionsForMonth(DisplayDate);
        await base.InitializeAsync();
    }

    // Source-generator hook: fires when user taps a different day
    partial void OnSelectedDateChanged(DateTime? value)
    {
        if (value.HasValue && _currentMonthSessions != null)
        {
            var localDate = value.Value.Date;
            var daySessions = _currentMonthSessions
                .Where(s => s.ScheduledAtUtc.ToLocalTime().Date == localDate)
                .ToList();
            SelectedDaySessions = new ObservableCollection<YourSessionDto>(daySessions);
        }
        else
        {
            SelectedDaySessions.Clear();
        }
    }

    // Source-generator hook: fires when user swipes to a different month
    partial void OnDisplayDateChanged(DateTime value)
    {
        _ = LoadSessionsForMonth(value);
    }

    private async Task LoadSessionsForMonth(DateTime monthDate)
    {
        var startUtc = new DateTime(monthDate.Year, monthDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddMonths(1).AddDays(-1).AddHours(23).AddMinutes(59).AddSeconds(59);

        await IsBusyFor(async () =>
        {
            var sessions = await _apiClient.SearchSessions(startUtc, endUtc);

            _currentMonthSessions = sessions;
            MonthSessionCount = sessions.Count;

            // Populate the static set used by the calendar cell badge converter
            DateHasSessionsConverter.DatesWithSessions.Clear();
            foreach (var session in sessions)
                DateHasSessionsConverter.DatesWithSessions.Add(session.ScheduledAtUtc.ToLocalTime().Date);

            // Re-filter if a date is already selected
            if (SelectedDate.HasValue)
                OnSelectedDateChanged(SelectedDate);
        });
    }
}
```

### 4. XAML: SfCalendar + session list

```xml
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:toolkit="http://schemas.syncfusion.com/maui/toolkit"
             xmlns:converters="clr-namespace:YourApp.Infrastructure.Converters"
             xmlns:vm="clr-namespace:YourApp.ViewModels"
             x:DataType="vm:YourCalendarViewModel"
             Title="Sessions">

    <ContentPage.Resources>
        <converters:DateHasSessionsConverter x:Key="DateHasSessionsConverter" />
    </ContentPage.Resources>

    <Grid RowDefinitions="Auto,*,Auto" Padding="12" RowSpacing="8">

        <!-- Month summary -->
        <Label Grid.Row="0"
               Text="{Binding MonthSessionCount, StringFormat='{0} sessions this month'}"
               FontSize="14" TextColor="Gray" />

        <!-- Syncfusion monthly calendar -->
        <toolkit:SfCalendar Grid.Row="1"
                             DisplayDate="{Binding DisplayDate, Mode=TwoWay}"
                             SelectedDate="{Binding SelectedDate, Mode=TwoWay}"
                             SelectionMode="Single"
                             AllowViewNavigation="False"
                             NavigationDirection="Horizontal">
            <toolkit:SfCalendar.MonthView>
                <toolkit:CalendarMonthView NumberOfVisibleWeeks="6">
                    <toolkit:CalendarMonthView.CellTemplate>
                        <DataTemplate>
                            <Grid RowDefinitions="*,Auto" Padding="1">
                                <Label Text="{Binding Date.Day}"
                                       HorizontalOptions="Center"
                                       VerticalOptions="Center"
                                       FontSize="14" />
                                <!-- Badge dot — visible only for dates with sessions -->
                                <BoxView Grid.Row="1"
                                         WidthRequest="5" HeightRequest="5"
                                         CornerRadius="2.5"
                                         Color="{AppThemeBinding Light=#6750A4, Dark=#D0BCFF}"
                                         HorizontalOptions="Center"
                                         VerticalOptions="Start"
                                         IsVisible="{Binding Date, Converter={StaticResource DateHasSessionsConverter}}" />
                            </Grid>
                        </DataTemplate>
                    </toolkit:CalendarMonthView.CellTemplate>
                </toolkit:CalendarMonthView>
            </toolkit:SfCalendar.MonthView>
        </toolkit:SfCalendar>

        <!-- Sessions for the selected day -->
        <Grid Grid.Row="2" RowDefinitions="Auto,*" MinimumHeightRequest="100">
            <Label Grid.Row="0" FontSize="15" FontAttributes="Bold" Padding="4,8,4,4">
                <Label.Text>
                    <Binding Path="SelectedDate" StringFormat="Sessions on {0:ddd, MMM d}">
                        <Binding.FallbackValue>
                            <x:String>Select a date</x:String>
                        </Binding.FallbackValue>
                    </Binding>
                </Label.Text>
            </Label>

            <CollectionView Grid.Row="1" ItemsSource="{Binding SelectedDaySessions}">
                <CollectionView.EmptyView>
                    <Label Text="No sessions on this day"
                           FontSize="14" TextColor="Gray"
                           HorizontalOptions="Center" Padding="20" />
                </CollectionView.EmptyView>

                <CollectionView.ItemTemplate>
                    <DataTemplate x:DataType="models:YourSessionDto">
                        <Border Stroke="LightGray" StrokeThickness="1"
                                StrokeShape="RoundRectangle 8"
                                Padding="12,10" Margin="0,3">
                            <Grid ColumnDefinitions="*,Auto">
                                <VerticalStackLayout Grid.Column="0" Spacing="2">
                                    <Label Text="{Binding Title}"
                                           FontSize="15" FontAttributes="Bold" />
                                    <Label Text="{Binding ScheduledAtUtc, StringFormat='{0:ddd, MMM d · HH:mm} UTC'}"
                                           FontSize="12" TextColor="Gray" />
                                </VerticalStackLayout>
                                <Label Grid.Column="1" Text="Full"
                                       FontSize="11" TextColor="Red"
                                       IsVisible="{Binding IsFull}"
                                       VerticalOptions="Center" />
                            </Grid>
                        </Border>
                    </DataTemplate>
                </CollectionView.ItemTemplate>
            </CollectionView>
        </Grid>
    </Grid>
</ContentPage>
```

### 5. Code-behind: trigger initial load

The ViewModel's `InitializeAsync` must be called when the page first appears. Use `OnAppearing` with an `IsInitialized` guard (assuming `BaseViewModel` provides this):

```csharp
public partial class YourCalendarPage : ContentPage
{
    private readonly YourCalendarViewModel _viewModel;

    public YourCalendarPage(YourCalendarViewModel model)
    {
        _viewModel = model;
        BindingContext = model;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!_viewModel.IsInitialized)
            await _viewModel.InitializeAsync();
    }
}
```

## How it works (execution flow)

```
Page appears
  └─ OnAppearing → ViewModel.InitializeAsync()
        └─ LoadSessionsForMonth(now)
              ├─ API call: POST /api/sessions/search (startUtc..endUtc)
              ├─ Populate DateHasSessionsConverter.DatesWithSessions (for badge dots)
              └─ Filter SelectedDaySessions if date selected

User swipes to next month
  └─ SfCalendar updates DisplayDate
        └─ TwoWay binding propagates to ViewModel.DisplayDate
              └─ [ObservableProperty] calls OnDisplayDateChanged(newDate)
                    └─ LoadSessionsForMonth(newDate) → repeat the cycle above

User taps a date
  └─ SfCalendar updates SelectedDate
        └─ TwoWay binding → OnSelectedDateChanged(date)
              └─ Filter _currentMonthSessions for that day → SelectedDaySessions
```

## Key design decisions

| Decision | Rationale |
|---|---|
| Static `HashSet<DateTime>` in converter | CellTemplate's `BindingContext` is a `CalendarMonthCell`, not the page's ViewModel. A static set avoids complex `x:Reference` or `RelativeSource` bindings. |
| `DisplayDate` two-way binding | The calendar natively updates this property when the user swipes — binding propagates the change to the ViewModel automatically. |
| `NumberOfVisibleWeeks="6"` | Ensures consistent height regardless of the month's length (no layout jumps). |
| `AllowViewNavigation="False"` | Prevents accidental switch to year view — keeps the UX focused on month navigation. |
| Convert UTC to local time | The API stores dates in UTC; the calendar and list display in the device's local timezone. |
