using System.Collections.ObjectModel;
using Microsoft.UI.Xaml.Controls;
using TimeZoneSwitcher.App.ViewModels;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Services;

namespace TimeZoneSwitcher.App.Views;

public sealed partial class WorldClockPage : Page
{
    private readonly AppStateService _state;
    private readonly ITimeZoneCatalogService _catalog;
    private readonly ITimeZoneConversionService _conversion;
    private readonly ClockTickerService _ticker;
    private readonly List<ClockCardViewModel> _allPopular = [];

    public ObservableCollection<ClockCardViewModel> FilteredClocks { get; } = [];

    public WorldClockPage()
    {
        _state = App.GetRequiredService<AppStateService>();
        _catalog = App.GetRequiredService<ITimeZoneCatalogService>();
        _conversion = App.GetRequiredService<ITimeZoneConversionService>();
        _ticker = App.GetRequiredService<ClockTickerService>();
        InitializeComponent();

        LoadPopularClocks();
        _ticker.Tick += (_, utcNow) =>
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                foreach (var c in _allPopular)
                {
                    c.UpdateTime(utcNow, _conversion, _state.Settings.Use24HourFormat, _state.Settings.ShowSeconds);
                    c.IsActiveSystemTimezone = _state.CurrentSystemTimeZone is not null &&
                                               string.Equals(_state.CurrentSystemTimeZone.IanaId, c.Model.IanaId, StringComparison.OrdinalIgnoreCase);
                }
            });
        };
    }

    private void LoadPopularClocks()
    {
        _allPopular.Clear();
        var favIds = new HashSet<string>(_state.FavoriteClocks.Select(f => f.Model.IanaId), StringComparer.OrdinalIgnoreCase);
        foreach (var item in _catalog.GetPopularTimeZones())
        {
            var card = new ClockCardViewModel(item, _conversion, _state.Settings.Use24HourFormat, _state.Settings.ShowSeconds)
            {
                IsFavorite = favIds.Contains(item.IanaId),
                IsActiveSystemTimezone = _state.CurrentSystemTimeZone is not null &&
                                           string.Equals(_state.CurrentSystemTimeZone.IanaId, item.IanaId, StringComparison.OrdinalIgnoreCase)
            };
            _allPopular.Add(card);
        }
        ApplyFilter(string.Empty);
    }

    private void ApplyFilter(string query)
    {
        FilteredClocks.Clear();
        var q = query.Trim();
        foreach (var card in _allPopular)
        {
            if (string.IsNullOrEmpty(q) ||
                card.Model.City.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                card.Model.Country.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                card.Model.IanaId.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                FilteredClocks.Add(card);
            }
        }
    }

    private void OnFilterTextChanged(object sender, TextChangedEventArgs e) =>
        ApplyFilter(FilterBox.Text);

    private async void OnCardSwitchRequested(object? sender, ClockCardViewModel card)
    {
        if (App.MainWindowInstance is MainWindow mw)
            await mw.RequestSwitchWithConfirmationAsync(card.Model);
    }

    private async void OnCardFavoriteToggled(object? sender, ClockCardViewModel card)
    {
        await _state.ToggleFavoriteAsync(card.Model.IanaId);
        card.IsFavorite = !card.IsFavorite;
    }

    private async void OnCardPinToggled(object? sender, ClockCardViewModel card)
    {
        await _state.TogglePinAsync(card.Model.IanaId);
        card.IsPinned = !card.IsPinned;
    }
}
