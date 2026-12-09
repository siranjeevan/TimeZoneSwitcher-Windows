using System.Text.RegularExpressions;

namespace TimeZoneSwitcher.ElevatedHelper.Authorization;

public static partial class InputValidator
{
    [GeneratedRegex(@"^[A-Za-z0-9\s\.\-\+\(\)\/&,']{2,127}$")]
    private static partial Regex WindowsTzIdPattern();

    [GeneratedRegex(@"^TimeZoneSwitcher_IPC_[a-fA-F0-9]{32}$")]
    private static partial Regex PipeNamePattern();

    public static bool IsValidWindowsTimeZoneId(string? id) =>
        !string.IsNullOrWhiteSpace(id) && WindowsTzIdPattern().IsMatch(id);

    public static bool IsValidPipeName(string? pipeName) =>
        !string.IsNullOrWhiteSpace(pipeName) && PipeNamePattern().IsMatch(pipeName);
}
