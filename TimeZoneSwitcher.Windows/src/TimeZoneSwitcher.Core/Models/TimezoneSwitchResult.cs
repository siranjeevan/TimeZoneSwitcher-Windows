namespace TimeZoneSwitcher.Core.Models;

public sealed record TimezoneSwitchResult
{
    public required bool Success { get; init; }
    public string? TargetIanaId { get; init; }
    public string? TargetWindowsId { get; init; }
    public string? VerifiedWindowsId { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
    public bool WasCancelled { get; init; }
    public bool PermissionUnavailable { get; init; }

    public static TimezoneSwitchResult Succeeded(string ianaId, string windowsId, string verifiedWindowsId) => new()
    {
        Success = true,
        TargetIanaId = ianaId,
        TargetWindowsId = windowsId,
        VerifiedWindowsId = verifiedWindowsId
    };

    public static TimezoneSwitchResult Cancelled(string ianaId) => new()
    {
        Success = false,
        TargetIanaId = ianaId,
        WasCancelled = true,
        ErrorCode = "UAC_CANCELLED",
        ErrorMessage = "Administrator elevation was cancelled by the user."
    };

    public static TimezoneSwitchResult Failed(string ianaId, string errorCode, string errorMessage, bool permissionUnavailable = false) => new()
    {
        Success = false,
        TargetIanaId = ianaId,
        ErrorCode = errorCode,
        ErrorMessage = errorMessage,
        PermissionUnavailable = permissionUnavailable
    };
}
