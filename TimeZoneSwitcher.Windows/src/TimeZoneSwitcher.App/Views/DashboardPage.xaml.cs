using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TimeZoneSwitcher.App.ViewModels;

namespace TimeZoneSwitcher.App.Views;

public sealed partial class DashboardPage : Page
{
    public AppStateService State { get; }

    public DashboardPage()
    {
        State = App.GetRequiredService<AppStateService>();
        InitializeComponent();
    }

    private void OnOpenCommandPaletteClick(object sender, RoutedEventArgs e)
    {
        if (App.MainWindowInstance is MainWindow mw)
            mw.OpenCommandPalette();
    }

    private void OnManageFavoritesClick(object sender, RoutedEventArgs e)
    {
        if (App.MainWindowInstance is MainWindow mw)
            mw.NavigateTo("Favorites");
    }

    private async void OnCardSwitchRequested(object? sender, ClockCardViewModel card)
    {
        if (App.MainWindowInstance is MainWindow mw)
            await mw.RequestSwitchWithConfirmationAsync(card.Model);
    }

    private async void OnCardFavoriteToggled(object? sender, ClockCardViewModel card)
    {
        await State.ToggleFavoriteAsync(card.Model.IanaId);
    }

    private async void OnCardPinToggled(object? sender, ClockCardViewModel card)
    {
        await State.TogglePinAsync(card.Model.IanaId);
    }
}
