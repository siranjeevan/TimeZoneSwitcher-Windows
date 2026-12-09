using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using TimeZoneSwitcher.App.Services;
using TimeZoneSwitcher.App.ViewModels;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Models;
using Windows.Graphics;
using WinRT.Interop;

namespace TimeZoneSwitcher.App.Views;

public sealed partial class MainWindow : Window
{
    private readonly AppStateService _state;
    private readonly ITimeZoneCatalogService _catalog;
    private readonly ITimeZoneSearchService _search;
    private bool _isDialogOpen;

    public bool AllowForceClose { get; set; }

    public MainWindow()
    {
        _state = App.GetRequiredService<AppStateService>();
        _catalog = App.GetRequiredService<ITimeZoneCatalogService>();
        _search = App.GetRequiredService<ITimeZoneSearchService>();
        var themeService = App.GetRequiredService<ThemeService>();

        InitializeComponent();
        SystemBackdrop = new MicaBackdrop();
        themeService.RegisterRoot(RootGrid);

        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
        if (File.Exists(iconPath))
            AppWindow.SetIcon(iconPath);

        var hwnd = WindowNative.GetWindowHandle(this);
        var dpi = GetDpiForWindow(hwnd);
        var scale = dpi > 0 ? dpi / 96.0 : 1.0;
        AppWindow.Resize(new SizeInt32((int)(1080 * scale), (int)(720 * scale)));
        AppWindow.Closing += OnAppWindowClosing;
        AppWindow.Changed += OnAppWindowChanged;

        NavView.SelectedItem = NavView.MenuItems[0];
        NavigateTo("Dashboard");
    }

    public void NavigateTo(string tag)
    {
        Type? pageType = tag switch
        {
            "Dashboard" => typeof(DashboardPage),
            "WorldClock" => typeof(WorldClockPage),
            "Explorer" => typeof(ExplorerPage),
            "Favorites" => typeof(FavoritesPage),
            "Recents" => typeof(RecentsPage),
            "About" => typeof(AboutPage),
            "Settings" => typeof(SettingsPage),
            _ => typeof(DashboardPage)
        };

        if (ContentFrame.CurrentSourcePageType != pageType)
            ContentFrame.Navigate(pageType);
    }

    public async void OpenCommandPalette()
    {
        if (_isDialogOpen || RootGrid.XamlRoot is null)
            return;

        _isDialogOpen = true;
        try
        {
            var dialog = new CommandPaletteDialog(_catalog, _search)
            {
                XamlRoot = RootGrid.XamlRoot
            };

            var res = await dialog.ShowAsync();
            if (res == ContentDialogResult.Primary && dialog.SelectedTimeZone is not null)
            {
                await RequestSwitchWithConfirmationAsync(dialog.SelectedTimeZone);
            }
        }
        finally
        {
            _isDialogOpen = false;
        }
    }

    public async Task RequestSwitchWithConfirmationAsync(TimeZoneItem target)
    {
        if (_state.Settings.ConfirmBeforeSwitching && RootGrid.XamlRoot is not null)
        {
            var confirm = new ContentDialog
            {
                XamlRoot = RootGrid.XamlRoot,
                Title = "Switch System Timezone?",
                Content = $"Change Windows system timezone to {target.DisplayTitle} ({target.IanaId}, {target.FormattedCurrentUtcOffset})?",
                PrimaryButtonText = "Switch Timezone",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Primary
            };

            if (await confirm.ShowAsync() != ContentDialogResult.Primary)
                return;
        }

        var result = await _state.SwitchTimeZoneAsync(target.IanaId);
        if (!result.Success && !result.WasCancelled && RootGrid.XamlRoot is not null)
        {
            var errDialog = new ContentDialog
            {
                XamlRoot = RootGrid.XamlRoot,
                Title = result.PermissionUnavailable ? "Permission Required" : "Timezone Switch Failed",
                Content = result.ErrorMessage ?? "An unexpected error occurred while changing the Windows timezone.",
                CloseButtonText = "OK"
            };
            await errDialog.ShowAsync();
        }
    }

    private void OnNavSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.IsSettingsSelected)
            NavigateTo("Settings");
        else if (args.SelectedItemContainer?.Tag is string tag)
            NavigateTo(tag);
    }

    private void OnCtrlKInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        OpenCommandPalette();
    }

    private void OnCommandPaletteButtonClick(object sender, RoutedEventArgs e) => OpenCommandPalette();

    private void OnAppWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (!AllowForceClose && _state.Settings.CloseToTray)
        {
            args.Cancel = true;
            AppWindow.Hide();
        }
    }

    private void OnAppWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (args.DidPresenterChange && AppWindow.Presenter is OverlappedPresenter p &&
            p.State == OverlappedPresenterState.Minimized && _state.Settings.MinimizeToTray)
        {
            AppWindow.Hide();
        }
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);
}
