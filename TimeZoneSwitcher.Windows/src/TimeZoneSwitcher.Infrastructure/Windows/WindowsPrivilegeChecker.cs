using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TimeZoneSwitcher.Infrastructure.Windows;

public static class WindowsPrivilegeChecker
{
    /// <summary>
    /// Attempts to enable SE_TIME_ZONE_NAME in the current process token.
    /// Returns true if the privilege is present and enabled; false otherwise.
    /// </summary>
    public static bool TryEnableTimeZonePrivilege(out int win32Error)
    {
        win32Error = 0;
        var processHandle = Process.GetCurrentProcess().Handle;

        if (!NativeTimeZoneApi.OpenProcessToken(
                processHandle,
                NativeTimeZoneApi.TOKEN_ADJUST_PRIVILEGES | NativeTimeZoneApi.TOKEN_QUERY,
                out var tokenHandle))
        {
            win32Error = Marshal.GetLastWin32Error();
            return false;
        }

        try
        {
            if (!NativeTimeZoneApi.LookupPrivilegeValue(null, NativeTimeZoneApi.SE_TIME_ZONE_NAME, out var luid))
            {
                win32Error = Marshal.GetLastWin32Error();
                return false;
            }

            var tp = new NativeTimeZoneApi.TOKEN_PRIVILEGES
            {
                PrivilegeCount = 1,
                Luid = luid,
                Attributes = NativeTimeZoneApi.SE_PRIVILEGE_ENABLED
            };

            if (!NativeTimeZoneApi.AdjustTokenPrivileges(tokenHandle, false, in tp, 0, IntPtr.Zero, IntPtr.Zero))
            {
                win32Error = Marshal.GetLastWin32Error();
                return false;
            }

            // AdjustTokenPrivileges returns true even when ERROR_NOT_ALL_ASSIGNED (1300) occurred
            var lastErr = Marshal.GetLastWin32Error();
            if (lastErr != NativeTimeZoneApi.ERROR_SUCCESS)
            {
                win32Error = lastErr;
                return false;
            }

            return true;
        }
        finally
        {
            NativeTimeZoneApi.CloseHandle(tokenHandle);
        }
    }
}
