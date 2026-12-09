using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Dispatching;
using TimeZoneSwitcher.App.Services;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Models;
using TimeZoneSwitcher.Core.Services;

namespace TimeZoneSwitcher.App.ViewModels;

/// <summary>
/// Central reactive state store shared across Dashboard, World Clock, Explorer, Tray Popup, and Settings.
/// </summary>
public sealed partial class AppStateService : ObservableObject
{
    private readonly ITimeZoneCatalogService _catalog;
    private readonly ITimeZoneConversionService _conversion;
    private readonly ISystemTimeZoneService _systemTz;
    private readonly IFavoritesRepository _favoritesRepo;
    private readonly IRecentTimezonesRepository _recentsRepo;
    private readonly ISettingsRepository _settingsRepo;
    private readonly INotificationService _notifications;
    private readonly IStartupService _startupService;
    private readonly ClockTickerService _ticker;
    private readonly ThemeService _themeService;
    private readonly TrayIconService _trayIconService;
    private DispatcherQueue? _uiQueue;

    [ObservableProperty] private TimeZoneItem? _currentSystemTimeZone;
    [ObservableProperty] private string _currentSystemTime = "--:--:--";
    [ObservableProperty] private string _currentSystemDate = string.Empty;
    [ObservableProperty] private bool _isSwitching;
    [ObservableProperty] private bool _hasDirectPrivilege;
    [ObservableProperty] private string? _lastError;
    [ObservableProperty] private AppSettingsData _settings = new();

    public ObservableCollection<ClockCardViewModel> FavoriteClocks { get; } = [];
    public ObservableCollection<ClockCardViewModel> PinnedClocks { get; } = [];
    public ObservableCollection<ClockCardViewModel> RecentClocks { get; } = [];
    public ObservableCollection<ClockCardViewModel> TaskbarBarClocks { get; } = [];

    public event EventHandler<TimezoneSwitchResult>? TimezoneSwitched;
    public event EventHandler? TaskbarBarUpdated;

    public AppStateService(
        ITimeZoneCatalogService catalog,
        ITimeZoneConversionService conversion,
        ISystemTimeZoneService systemTz,
        IFavoritesRepository favoritesRepo,
        IRecentTimezonesRepository recentsRepo,
        ISettingsRepository settingsRepo,
        INotificationService notifications,
        IStartupService startupService,
        ClockTickerService ticker,
        ThemeService themeService,
        TrayIconService trayIconService)
    {
        _catalog = catalog;
        _conversion = conversion;
        _systemTz = systemTz;
        _favoritesRepo = favoritesRepo;
        _recentsRepo = recentsRepo;
        _settingsRepo = settingsRepo;
        _notifications = notifications;
        _startupService = startupService;
        _ticker = ticker;
        _themeService = themeService;
        _trayIconService = trayIconService;
    }

    public async Task InitializeAsync(DispatcherQueue uiQueue)
    {
        _uiQueue = uiQueue;
        Settings = await _settingsRepo.GetSettingsAsync();
        _themeService.ApplyTheme(Settings.Theme);
        if (Settings.LaunchAtStartup)
        {
            await _startupService.SetStartupEnabledAsync(true);
        }
        HasDirectPrivilege = _systemTz.HasDirectTimeZonePrivilege();

        RefreshCurrentSystemTimeZone();
        await ReloadCollectionsAsync();

        _ticker.Tick += OnClockTick;
        _ticker.Start();
    }

    public void RefreshCurrentSystemTimeZone()
    {
        var ianaId = _systemTz.GetCurrentIanaTimeZoneId();
        var item = _catalog.FindByIanaId(ianaId)
                   ?? _catalog.FindByWindowsId(_systemTz.GetCurrentWindowsTimeZoneId())
                   ?? _catalog.GetAllTimeZones().FirstOrDefault();

        CurrentSystemTimeZone = item;
        UpdateActiveFlags();
        RebuildTaskbarBarClocks();
        UpdateClockSnapshots(DateTimeOffset.UtcNow);
    }

    public async Task ReloadCollectionsAsync()
    {
        var favs = await _favoritesRepo.GetFavoritesAsync();
        var pinned = await _favoritesRepo.GetPinnedAsync();
        var recents = await _recentsRepo.GetRecentsAsync(20);

        var favSet = new HashSet<string>(favs.Select(f => f.IanaTimezoneId), StringComparer.OrdinalIgnoreCase);
        var pinSet = new HashSet<string>(pinned.Select(p => p.IanaTimezoneId), StringComparer.OrdinalIgnoreCase);

        FavoriteClocks.Clear();
        foreach (var fav in favs)
        {
            var item = _catalog.FindByIanaId(fav.IanaTimezoneId);
            if (item is not null)
                FavoriteClocks.Add(CreateCard(item, favSet, pinSet));
        }

        PinnedClocks.Clear();
        foreach (var pin in pinned)
        {
            var item = _catalog.FindByIanaId(pin.IanaTimezoneId);
            if (item is not null)
                PinnedClocks.Add(CreateCard(item, favSet, pinSet));
        }

        RecentClocks.Clear();
        foreach (var rec in recents)
        {
            var item = _catalog.FindByIanaId(rec.IanaTimezoneId);
            if (item is not null)
                RecentClocks.Add(CreateCard(item, favSet, pinSet));
        }

        RebuildTaskbarBarClocks();
    }

    public async Task<TimezoneSwitchResult> SwitchTimeZoneAsync(string ianaId, CancellationToken ct = default)
    {
        IsSwitching = true;
        LastError = null;
        try
        {
            var result = await _systemTz.SwitchTimeZoneAsync(ianaId, ct);
            if (result.Success)
            {
                await _recentsRepo.RecordUsageAsync(ianaId, ct);
                RefreshCurrentSystemTimeZone();
                await ReloadCollectionsAsync();

                var item = _catalog.FindByIanaId(ianaId);
                if (Settings.ShowNotifications && item is not null)
                {
                    _notifications.ShowTimezoneSwitched(
                        $"{item.StandardName} ({item.City})",
                        item.IanaId,
                        item.FormattedCurrentUtcOffset);
                }
            }
            else if (!result.WasCancelled)
            {
                LastError = result.ErrorMessage;
                var item = _catalog.FindByIanaId(ianaId);
                var label = item?.DisplayTitle ?? ianaId;

                if (Settings.ShowNotifications)
                {
                    if (result.PermissionUnavailable)
                        _notifications.ShowPermissionUnavailable(result.ErrorMessage ?? "Elevation unavailable.");
                    else
                        _notifications.ShowTimezoneSwitchFailed(label, result.ErrorMessage ?? "Unknown error.");
                }
            }

            TimezoneSwitched?.Invoke(this, result);
            return result;
        }
        finally
        {
            IsSwitching = false;
        }
    }

    public async Task ToggleFavoriteAsync(string ianaId)
    {
        if (await _favoritesRepo.IsFavoriteAsync(ianaId))
            await _favoritesRepo.RemoveFavoriteAsync(ianaId);
        else
            await _favoritesRepo.AddFavoriteAsync(ianaId);

        await ReloadCollectionsAsync();
    }

    public async Task MoveFavoriteAsync(string ianaId, int delta)
    {
        var ids = FavoriteClocks.Select(c => c.Model.IanaId).ToList();
        var idx = ids.FindIndex(id => string.Equals(id, ianaId, StringComparison.OrdinalIgnoreCase));
        var target = idx + delta;
        if (idx < 0 || target < 0 || target >= ids.Count)
            return;

        (ids[idx], ids[target]) = (ids[target], ids[idx]);
        await _favoritesRepo.ReorderFavoritesAsync(ids);
        await ReloadCollectionsAsync();
    }

    public async Task TogglePinAsync(string ianaId)
    {
        var pinned = await _favoritesRepo.GetPinnedAsync();
        if (pinned.Any(p => string.Equals(p.IanaTimezoneId, ianaId, StringComparison.OrdinalIgnoreCase)))
            await _favoritesRepo.UnpinAsync(ianaId);
        else
            await _favoritesRepo.PinAsync(ianaId);

        await ReloadCollectionsAsync();
    }

    public async Task RemoveRecentAsync(string ianaId)
    {
        await _recentsRepo.RemoveRecentAsync(ianaId);
        await ReloadCollectionsAsync();
    }

    public async Task ClearRecentsAsync()
    {
        await _recentsRepo.ClearRecentsAsync();
        await ReloadCollectionsAsync();
    }

    public async Task UpdateSettingsAsync(AppSettingsData updated)
    {
        Settings = updated;
        await _settingsRepo.SaveSettingsAsync(updated);
        _themeService.ApplyTheme(updated.Theme);
        await _startupService.SetStartupEnabledAsync(updated.LaunchAtStartup);
        RebuildTaskbarBarClocks();
        UpdateClockSnapshots(DateTimeOffset.UtcNow);
    }

    private void RebuildTaskbarBarClocks()
    {
        var source = PinnedClocks.Count > 0 ? PinnedClocks : FavoriteClocks;
        var activeId = CurrentSystemTimeZone?.IanaId;

        TaskbarBarClocks.Clear();
        foreach (var card in source)
        {
            if (Settings.HideActiveFromTaskbarBar &&
                activeId is not null &&
                string.Equals(card.Model.IanaId, activeId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            TaskbarBarClocks.Add(CreateCard(
                card.Model,
                new HashSet<string>(FavoriteClocks.Select(f => f.Model.IanaId), StringComparer.OrdinalIgnoreCase),
                new HashSet<string>(PinnedClocks.Select(p => p.Model.IanaId), StringComparer.OrdinalIgnoreCase)));
        }

        TaskbarBarUpdated?.Invoke(this, EventArgs.Empty);
    }

    private ClockCardViewModel CreateCard(TimeZoneItem item, HashSet<string> favSet, HashSet<string> pinSet)
    {
        var card = new ClockCardViewModel(item, _conversion, Settings.Use24HourFormat, Settings.ShowSeconds)
        {
            IsFavorite = favSet.Contains(item.IanaId),
            IsPinned = pinSet.Contains(item.IanaId),
            IsActiveSystemTimezone = CurrentSystemTimeZone is not null &&
                                     string.Equals(CurrentSystemTimeZone.IanaId, item.IanaId, StringComparison.OrdinalIgnoreCase)
        };
        return card;
    }

    private void UpdateActiveFlags()
    {
        var activeId = CurrentSystemTimeZone?.IanaId;
        foreach (var card in FavoriteClocks.Concat(PinnedClocks).Concat(RecentClocks))
        {
            card.IsActiveSystemTimezone = activeId is not null &&
                                          string.Equals(card.Model.IanaId, activeId, StringComparison.OrdinalIgnoreCase);
        }
    }

    private void OnClockTick(object? sender, DateTimeOffset utcNow)
    {
        _uiQueue?.TryEnqueue(() => UpdateClockSnapshots(utcNow));
    }

    private void UpdateClockSnapshots(DateTimeOffset utcNow)
    {
        if (CurrentSystemTimeZone is not null)
        {
            var snap = _conversion.GetSnapshot(CurrentSystemTimeZone, utcNow, Settings.Use24HourFormat, Settings.ShowSeconds);
            CurrentSystemTime = snap.FormattedTime;
            CurrentSystemDate = snap.FormattedDate;
            _trayIconService.UpdateTooltip(
                $"{CurrentSystemTimeZone.City} ({snap.Abbreviation}) • {snap.FormattedTime}",
                $"{CurrentSystemTimeZone.City} ({snap.FormattedUtcOffset})");
        }

        foreach (var card in FavoriteClocks)
            card.UpdateTime(utcNow, _conversion, Settings.Use24HourFormat, Settings.ShowSeconds);

        foreach (var card in PinnedClocks)
            card.UpdateTime(utcNow, _conversion, Settings.Use24HourFormat, Settings.ShowSeconds);

        foreach (var card in RecentClocks)
            card.UpdateTime(utcNow, _conversion, Settings.Use24HourFormat, Settings.ShowSeconds);

        foreach (var card in TaskbarBarClocks)
            card.UpdateTime(utcNow, _conversion, Settings.Use24HourFormat, Settings.ShowSeconds);
    }
}
