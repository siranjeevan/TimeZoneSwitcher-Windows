using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using TimeZoneSwitcher.App.Services;
using TimeZoneSwitcher.App.ViewModels;
using TimeZoneSwitcher.App.Views;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Services;
using TimeZoneSwitcher.Infrastructure.Database;
using TimeZoneSwitcher.Infrastructure.Notifications;
using TimeZoneSwitcher.Infrastructure.Repositories;
using TimeZoneSwitcher.Infrastructure.Windows;

namespace TimeZoneSwitcher.App;

public partial class App : Application
{
    private static ServiceProvider? _services;
    private static SingleInstanceService? _singleInstance;
    private static TrayPopupWindow? _trayPopup;
    private static DispatcherQueue? _uiQueue;

    public static MainWindow? MainWindowInstance { get; private set; }

    public App()
    {
        InitializeComponent();
        ConfigureServices();
    }

    public static T GetRequiredService<T>() where T : notnull =>
        _services!.GetRequiredService<T>();

    private static void ConfigureServices()
    {
        var sc = new ServiceCollection();

        sc.AddLogging(b =>
        {
            b.AddDebug();
            b.SetMinimumLevel(LogLevel.Information);
        });

        // Core
        sc.AddSingleton<ITimeZoneCatalogService, TimeZoneCatalogService>();
        sc.AddSingleton<ITimeZoneConversionService, TimeZoneConversionService>();
        sc.AddSingleton<ITimeZoneSearchService, TimeZoneSearchService>();
        sc.AddSingleton<ClockTickerService>();

        // Infrastructure
        sc.AddSingleton(_ => new SqliteDbContext());
        sc.AddSingleton<DatabaseMigrator>();
        sc.AddSingleton<IFavoritesRepository, FavoritesRepository>();
        sc.AddSingleton<IRecentTimezonesRepository, RecentTimezonesRepository>();
        sc.AddSingleton<ISettingsRepository, SettingsRepository>();
        sc.AddSingleton<ISystemTimeZoneService, SystemTimeZoneService>();
        sc.AddSingleton<INotificationService, WindowsNotificationService>();
        sc.AddSingleton<IStartupService, WindowsStartupService>();

        // App Services & State
        sc.AddSingleton<ThemeService>();
        sc.AddSingleton<TrayIconService>();
        sc.AddSingleton<AppStateService>();

        _services = sc.BuildServiceProvider();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        _singleInstance = new SingleInstanceService();
        if (!_singleInstance.TryAcquirePrimary())
        {
            Exit();
            return;
        }

        _uiQueue = DispatcherQueue.GetForCurrentThread();

        var migrator = GetRequiredService<DatabaseMigrator>();
        await migrator.InitializeAsync();

        var state = GetRequiredService<AppStateService>();
        await state.InitializeAsync(_uiQueue);

        var tray = GetRequiredService<TrayIconService>();
        tray.Initialize();
        tray.LeftClick += (_, _) => _uiQueue.TryEnqueue(ToggleTrayPopup);
        tray.OpenDashboardRequested += (_, _) => _uiQueue.TryEnqueue(ShowMainWindow);
        tray.ExitRequested += (_, _) => _uiQueue.TryEnqueue(ExitApplication);

        _singleInstance.ActivateRequested += (_, _) => _uiQueue.TryEnqueue(ShowMainWindow);

        MainWindowInstance = new MainWindow();
        _trayPopup = new TrayPopupWindow();

        var startMinimized = Environment.GetCommandLineArgs().Contains("--minimized", StringComparer.OrdinalIgnoreCase)
                             || state.Settings.StartMinimized;

        if (!startMinimized)
        {
            MainWindowInstance.Activate();
        }
    }

    public static void ShowMainWindow()
    {
        if (MainWindowInstance is null)
            return;

        MainWindowInstance.AppWindow.Show(true);
        MainWindowInstance.Activate();
    }

    private static void ToggleTrayPopup()
    {
        _trayPopup?.ToggleNearTaskbar();
    }

    public static void ExitApplication()
    {
        GetRequiredService<TrayIconService>().Dispose();
        GetRequiredService<ClockTickerService>().Dispose();
        _singleInstance?.Dispose();

        if (MainWindowInstance is not null)
        {
            MainWindowInstance.AllowForceClose = true;
            MainWindowInstance.Close();
        }

        _trayPopup?.Close();
        Current.Exit();
    }
}
