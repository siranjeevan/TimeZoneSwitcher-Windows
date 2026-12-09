using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TimeZoneSwitcher.App.ViewModels;

namespace TimeZoneSwitcher.App.Views;

public sealed partial class FavoritesPage : Page
{
    public AppStateService State { get; }

    public FavoritesPage()
    {
        State = App.GetRequiredService<AppStateService>();
        InitializeComponent();
    }

    private async void OnMoveUpClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string id)
            await State.MoveFavoriteAsync(id, -1);
    }

    private async void OnMoveDownClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string id)
            await State.MoveFavoriteAsync(id, 1);
    }

    private async void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string id)
            await State.ToggleFavoriteAsync(id);
    }

    private async void OnSwitchClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is ClockCardViewModel card && App.MainWindowInstance is MainWindow mw)
            await mw.RequestSwitchWithConfirmationAsync(card.Model);
    }
}
