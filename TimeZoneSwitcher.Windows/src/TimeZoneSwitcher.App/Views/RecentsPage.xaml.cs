using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TimeZoneSwitcher.App.ViewModels;

namespace TimeZoneSwitcher.App.Views;

public sealed partial class RecentsPage : Page
{
    public AppStateService State { get; }

    public RecentsPage()
    {
        State = App.GetRequiredService<AppStateService>();
        InitializeComponent();
    }

    private async void OnClearAllClick(object sender, RoutedEventArgs e) =>
        await State.ClearRecentsAsync();

    private async void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string id)
            await State.RemoveRecentAsync(id);
    }

    private async void OnSwitchClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is ClockCardViewModel card && App.MainWindowInstance is MainWindow mw)
            await mw.RequestSwitchWithConfirmationAsync(card.Model);
    }
}
