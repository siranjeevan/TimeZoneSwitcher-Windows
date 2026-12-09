using System.Runtime.InteropServices;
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
using WinRT.Interop;

namespace TimeZoneSwitcher.App;

public partial class App : Application
{
    private static ServiceProvider? _services;
    private static SingleInstanceService? _singleInstance;
    private static TrayPopupWindow? _trayPopup;
    private static DispatcherQueue? _uiQueue;
    private static int _cleanedUp;

    public static MainWindow? MainWindowInstance { get; private set; }

    public App()
    {
        UnhandledException += (_, e) =>
        {
            LogCrash($"UnhandledException: {e.Exception}");
        };
        InitializeComponent();
        ConfigureServices();
    }

    private static void LogCrash(string text)
    {
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TimeZoneSwitcher");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "startup.log"), $"[{DateTimeOffset.Now:O}] {text}{Environment.NewLine}");
        }
        catch { }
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
        try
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
        catch (Exception ex)
        {
            LogCrash($"OnLaunched exception: {ex}");
            throw;
        }
    }

    public static void ShowMainWindow()
    {
        if (MainWindowInstance is null)
            return;

        MainWindowInstance.AppWindow.Show(true);
        MainWindowInstance.Activate();
        SetForegroundWindow(WindowNative.GetWindowHandle(MainWindowInstance));
    }

    private static void ToggleTrayPopup()
    {
        _trayPopup?.ToggleNearTaskbar();
    }

    public static void ExitApplication()
    {
        if (Interlocked.Exchange(ref _cleanedUp, 1) != 0)
            return;

        try { GetRequiredService<ClockTickerService>().Dispose(); } catch { }
        try { GetRequiredService<TrayIconService>().Dispose(); } catch { }
        try { _singleInstance?.Dispose(); } catch { }

        if (MainWindowInstance is not null)
        {
            MainWindowInstance.AllowForceClose = true;
            try { MainWindowInstance.Close(); } catch { }
        }

        try { _trayPopup?.Close(); } catch { }
        Current.Exit();
        Environment.Exit(0);
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
}
