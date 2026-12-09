using CommunityToolkit.Mvvm.ComponentModel;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Models;

namespace TimeZoneSwitcher.App.ViewModels;

/// <summary>
/// Observable clock card view model that updates only its time/date/DST properties on each tick
/// without rebuilding UI collections.
/// </summary>
public sealed partial class ClockCardViewModel : ObservableObject
{
    public TimeZoneItem Model { get; }

    [ObservableProperty] private string _formattedTime = "--:--";
    [ObservableProperty] private string _compactBarTime = "--:--";
    [ObservableProperty] private string _formattedDate = string.Empty;
    [ObservableProperty] private string _formattedUtcOffset = string.Empty;
    [ObservableProperty] private string _abbreviation = string.Empty;
    [ObservableProperty] private bool _isDaytime = true;
    [ObservableProperty] private bool _isDaylightSaving;
    [ObservableProperty] private bool _isActiveSystemTimezone;
    [ObservableProperty] private bool _isFavorite;
    [ObservableProperty] private bool _isPinned;

    public string ShortLabel => DeriveShortLabel(Model);
    public string CompactBarText => $"{ShortLabel} • {CompactBarTime}";
    public string DayNightGlyph => IsDaytime ? "☀️" : "🌙";
    public string DayNightLabel => IsDaytime ? "Day" : "Night";
    public string DstBadgeText => IsDaylightSaving ? "DST" : (Model.SupportsDaylightSaving ? "STD" : string.Empty);
    public bool HasDstBadge => Model.SupportsDaylightSaving;

    public ClockCardViewModel(TimeZoneItem model, ITimeZoneConversionService conversion, bool use24h, bool showSeconds)
    {
        Model = model;
        UpdateTime(DateTimeOffset.UtcNow, conversion, use24h, showSeconds);
    }

    public void UpdateTime(DateTimeOffset utcNow, ITimeZoneConversionService conversion, bool use24h, bool showSeconds)
    {
        var snap = conversion.GetSnapshot(Model, utcNow, use24h, showSeconds);
        var compactSnap = conversion.GetSnapshot(Model, utcNow, use24h, showSeconds: false);
        FormattedTime = snap.FormattedTime;
        if (CompactBarTime != compactSnap.FormattedTime)
        {
            CompactBarTime = compactSnap.FormattedTime;
            OnPropertyChanged(nameof(CompactBarText));
        }
        FormattedDate = snap.FormattedDate;
        FormattedUtcOffset = snap.FormattedUtcOffset;
        Abbreviation = snap.Abbreviation;

        if (IsDaytime != snap.IsDaytime)
        {
            IsDaytime = snap.IsDaytime;
            OnPropertyChanged(nameof(DayNightGlyph));
            OnPropertyChanged(nameof(DayNightLabel));
        }

        if (IsDaylightSaving != snap.IsDaylightSaving)
        {
            IsDaylightSaving = snap.IsDaylightSaving;
            OnPropertyChanged(nameof(DstBadgeText));
        }
    }

    private static string DeriveShortLabel(TimeZoneItem model)
    {
        if (string.Equals(model.Country, "India", StringComparison.OrdinalIgnoreCase))
            return "IND";
        if (string.Equals(model.City, "Los Angeles", StringComparison.OrdinalIgnoreCase))
            return "LOS";
        if (string.Equals(model.City, "New York", StringComparison.OrdinalIgnoreCase))
            return "NYC";
        if (string.Equals(model.City, "London", StringComparison.OrdinalIgnoreCase))
            return "LON";
        if (string.Equals(model.City, "Tokyo", StringComparison.OrdinalIgnoreCase))
            return "TYO";

        var clean = new string(model.City.Where(char.IsLetter).ToArray());
        return clean.Length >= 3 ? clean[..3].ToUpperInvariant() : model.City.ToUpperInvariant();
    }
}
