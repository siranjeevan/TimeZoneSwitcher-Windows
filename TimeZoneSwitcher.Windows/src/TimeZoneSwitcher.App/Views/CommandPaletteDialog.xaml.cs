using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Models;
using Windows.System;

namespace TimeZoneSwitcher.App.Views;

public sealed partial class CommandPaletteDialog : ContentDialog
{
    private readonly ITimeZoneCatalogService _catalog;
    private readonly ITimeZoneSearchService _search;
    private readonly IReadOnlyList<TimeZoneItem> _all;

    public TimeZoneItem? SelectedTimeZone => (ResultsList.SelectedItem as SearchResult)?.Item;

    public CommandPaletteDialog(ITimeZoneCatalogService catalog, ITimeZoneSearchService search)
    {
        _catalog = catalog;
        _search = search;
        _all = _catalog.GetAllTimeZones();
        InitializeComponent();
        UpdateResults(string.Empty);
        Loaded += (_, _) => SearchInput.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e) =>
        UpdateResults(SearchInput.Text);

    private void UpdateResults(string query)
    {
        var results = _search.Search(query, _all, 30);
        ResultsList.ItemsSource = results;
        if (results.Count > 0)
            ResultsList.SelectedIndex = 0;
    }

    private void OnSearchKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Down && ResultsList.Items.Count > 0)
        {
            ResultsList.SelectedIndex = Math.Min(ResultsList.SelectedIndex + 1, ResultsList.Items.Count - 1);
            e.Handled = true;
        }
        else if (e.Key == VirtualKey.Up && ResultsList.Items.Count > 0)
        {
            ResultsList.SelectedIndex = Math.Max(ResultsList.SelectedIndex - 1, 0);
            e.Handled = true;
        }
    }

    private void OnResultDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if (SelectedTimeZone is not null)
            Hide();
    }
}
