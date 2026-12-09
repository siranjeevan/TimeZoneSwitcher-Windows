using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TimeZoneSwitcher.App.ViewModels;

namespace TimeZoneSwitcher.App.Controls;

public sealed partial class ClockCardControl : UserControl
{
    public static readonly DependencyProperty ViewModelProperty =
        DependencyProperty.Register(
            nameof(ViewModel),
            typeof(ClockCardViewModel),
            typeof(ClockCardControl),
            new PropertyMetadata(null));

    public ClockCardViewModel? ViewModel
    {
        get => (ClockCardViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    public event EventHandler<ClockCardViewModel>? SwitchRequested;
    public event EventHandler<ClockCardViewModel>? FavoriteToggled;
    public event EventHandler<ClockCardViewModel>? PinToggled;

    public ClockCardControl()
    {
        InitializeComponent();
    }

    public string GetFavoriteGlyph(bool isFavorite) => isFavorite ? "\uE735" : "\uE734";
    public string GetPinGlyph(bool isPinned) => isPinned ? "\uE840" : "\uE718";
    public bool InvertBool(bool value) => !value;
    public string GetSwitchButtonText(bool isActive) => isActive ? "Current" : "Set System";

    private void OnSwitchClick(object sender, RoutedEventArgs e)
    {
        if (ViewModel is not null)
            SwitchRequested?.Invoke(this, ViewModel);
    }

    private void OnFavoriteClick(object sender, RoutedEventArgs e)
    {
        if (ViewModel is not null)
            FavoriteToggled?.Invoke(this, ViewModel);
    }

    private void OnPinClick(object sender, RoutedEventArgs e)
    {
        if (ViewModel is not null)
            PinToggled?.Invoke(this, ViewModel);
    }
}
