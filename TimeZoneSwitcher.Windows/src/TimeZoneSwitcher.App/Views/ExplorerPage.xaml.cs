using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TimeZoneSwitcher.App.ViewModels;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Models;
using TimeZoneSwitcher.Core.Timezone;

namespace TimeZoneSwitcher.App.Views;

public sealed partial class ExplorerPage : Page
{
    private readonly ITimeZoneCatalogService _catalog;
    private readonly AppStateService _state;
    private IReadOnlyList<TimeZoneItem> _currentRegionItems = [];

    public ExplorerPage()
    {
        _catalog = App.GetRequiredService<ITimeZoneCatalogService>();
        _state = App.GetRequiredService<AppStateService>();
        InitializeComponent();

        foreach (var region in _catalog.GetRegions())
        {
            RegionSelector.Items.Add(new ListViewItem
            {
                Content = FriendlyLocationData.GetRegionDisplayName(region),
                Tag = region
            });
        }

        if (RegionSelector.Items.Count > 0)
            RegionSelector.SelectedIndex = 0;
    }

    private void OnRegionSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RegionSelector.SelectedItem is ListViewItem item && item.Tag is string region)
        {
            _currentRegionItems = _catalog.GetByRegion(region);
            ApplyFilter();
        }
    }

    private void OnFilterChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        var q = RegionFilterBox.Text.Trim();
        var filtered = string.IsNullOrEmpty(q)
            ? _currentRegionItems
            : _currentRegionItems.Where(t =>
                t.City.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                t.Country.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                t.IanaId.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                t.WindowsId.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

        TimeZonesList.ItemsSource = filtered;
    }

    private async void OnFavoriteClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string ianaId)
            await _state.ToggleFavoriteAsync(ianaId);
    }

    private async void OnSwitchClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is TimeZoneItem item && App.MainWindowInstance is MainWindow mw)
            await mw.RequestSwitchWithConfirmationAsync(item);
    }
}
