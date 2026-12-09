using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TimeZoneSwitcher.App.Services;
using TimeZoneSwitcher.App.ViewModels;
using TimeZoneSwitcher.Core.Interfaces;
using Windows.Graphics;
using WinRT.Interop;

namespace TimeZoneSwitcher.App.Views;

public sealed partial class TrayPopupWindow : Window
{
    private readonly ITimeZoneCatalogService _catalog;
    private readonly ITimeZoneSearchService _search;
    private readonly ITimeZoneConversionService _conversion;
    private readonly OverlappedPresenter _presenter;

    public AppStateService State { get; }

    public TrayPopupWindow()
    {
        State = App.GetRequiredService<AppStateService>();
        _catalog = App.GetRequiredService<ITimeZoneCatalogService>();
        _search = App.GetRequiredService<ITimeZoneSearchService>();
        _conversion = App.GetRequiredService<ITimeZoneConversionService>();
        var themeService = App.GetRequiredService<ThemeService>();

        InitializeComponent();
        SystemBackdrop = new DesktopAcrylicBackdrop();
        themeService.RegisterRoot(PopupRoot);

        _presenter = OverlappedPresenter.CreateForContextMenu();
        _presenter.IsAlwaysOnTop = true;
        _presenter.IsResizable = false;
        _presenter.SetBorderAndTitleBar(true, false);
        AppWindow.SetPresenter(_presenter);
        var scale = GetDpiScale();
        AppWindow.Resize(new SizeInt32((int)(400 * scale), (int)(480 * scale)));

        Activated += (_, args) =>
        {
            if (args.WindowActivationState == WindowActivationState.Deactivated)
                AppWindow.Hide();
        };

        PopupRoot.KeyDown += (_, args) =>
        {
            if (args.Key == Windows.System.VirtualKey.Escape)
            {
                AppWindow.Hide();
                args.Handled = true;
            }
        };

        RefreshQuickList();
    }

    public void ToggleNearTaskbar()
    {
        if (AppWindow.IsVisible)
        {
            AppWindow.Hide();
            return;
        }

        var scale = GetDpiScale();
        var displayArea = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
        var workArea = displayArea.WorkArea;
        var width = (int)(400 * scale);
        var height = (int)(480 * scale);
        var margin = (int)(12 * scale);
        var x = workArea.X + workArea.Width - width - margin;
        var y = workArea.Y + workArea.Height - height - margin;

        AppWindow.MoveAndResize(new RectInt32(x, y, width, height));
        RefreshQuickList();
        AppWindow.Show(true);
        Activate();
        SetForegroundWindow(WindowNative.GetWindowHandle(this));
        QuickSearchBox.Focus(FocusState.Programmatic);
    }

    private double GetDpiScale()
    {
        var hwnd = WindowNative.GetWindowHandle(this);
        var dpi = GetDpiForWindow(hwnd);
        return dpi > 0 ? dpi / 96.0 : 1.0;
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    private void RefreshQuickList()
    {
        var query = QuickSearchBox.Text.Trim();
        if (string.IsNullOrEmpty(query))
        {
            QuickList.ItemsSource = State.FavoriteClocks.Count > 0
                ? State.FavoriteClocks
                : State.RecentClocks;
            return;
        }

        var results = _search.Search(query, _catalog.GetAllTimeZones(), 12);
        QuickList.ItemsSource = results.Select(r =>
            new ClockCardViewModel(r.Item, _conversion, State.Settings.Use24HourFormat, State.Settings.ShowSeconds)).ToList();
    }

    private void OnQuickSearchChanged(object sender, TextChangedEventArgs e) => RefreshQuickList();

    private async void OnQuickItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is ClockCardViewModel card)
        {
            AppWindow.Hide();
            await State.SwitchTimeZoneAsync(card.Model.IanaId);
        }
    }

    private void OnOpenDashboardClick(object sender, RoutedEventArgs e)
    {
        AppWindow.Hide();
        App.ShowMainWindow();
    }

    private void OnExitClick(object sender, RoutedEventArgs e)
    {
        App.ExitApplication();
    }
}
