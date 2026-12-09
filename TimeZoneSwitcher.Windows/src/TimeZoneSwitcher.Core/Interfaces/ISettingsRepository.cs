using TimeZoneSwitcher.Core.Models;

namespace TimeZoneSwitcher.Core.Interfaces;

public interface ISettingsRepository
{
    Task<AppSettingsData> GetSettingsAsync(CancellationToken ct = default);
    Task SaveSettingsAsync(AppSettingsData settings, CancellationToken ct = default);
    Task ResetSettingsAsync(CancellationToken ct = default);
    Task<string> ExportSettingsJsonAsync(CancellationToken ct = default);
    Task ImportSettingsJsonAsync(string json, CancellationToken ct = default);
}
