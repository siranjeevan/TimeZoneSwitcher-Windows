using System.Runtime.InteropServices;

namespace TimeZoneSwitcher.ElevatedHelper.Timezone;

public static class ElevatedTimeZoneSetter
{
    private const int ERROR_SUCCESS = 0;
    private const int ERROR_NO_MORE_ITEMS = 259;
    private static readonly IntPtr HWND_BROADCAST = new(0xffff);
    private const uint WM_SETTINGCHANGE = 0x001A;
    private const uint SMTO_ABORTIFHUNG = 0x0002;

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEMTIME
    {
        public ushort wYear, wMonth, wDayOfWeek, wDay, wHour, wMinute, wSecond, wMilliseconds;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DYNAMIC_TIME_ZONE_INFORMATION
    {
        public int Bias;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string StandardName;
        public SYSTEMTIME StandardDate;
        public int StandardBias;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DaylightName;
        public SYSTEMTIME DaylightDate;
        public int DaylightBias;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string TimeZoneKeyName;
        [MarshalAs(UnmanagedType.U1)]
        public bool DynamicDaylightTimeDisabled;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint GetDynamicTimeZoneInformation(out DYNAMIC_TIME_ZONE_INFORMATION pTimeZoneInformation);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetDynamicTimeZoneInformation(in DYNAMIC_TIME_ZONE_INFORMATION lpTimeZoneInformation);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint EnumDynamicTimeZoneInformation(uint dwIndex, out DYNAMIC_TIME_ZONE_INFORMATION lpTimeZoneInformation);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(
        IntPtr hWnd, uint Msg, UIntPtr wParam, string lParam, uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);

    public static (bool Success, string? VerifiedWindowsId, string? ErrorCode, string? ErrorMessage) SetTimeZone(string windowsTzId)
    {
        if (!TryFindDynamicTimeZone(windowsTzId, out var dtzi))
        {
            return (false, null, "UNKNOWN_WINDOWS_TZ", $"Windows timezone '{windowsTzId}' does not exist on this system.");
        }

        if (!SetDynamicTimeZoneInformation(in dtzi))
        {
            var err = Marshal.GetLastWin32Error();
            return (false, null, $"WIN32_{err}", $"SetDynamicTimeZoneInformation failed with Win32 error {err}.");
        }

        SendMessageTimeout(HWND_BROADCAST, WM_SETTINGCHANGE, UIntPtr.Zero, "intl", SMTO_ABORTIFHUNG, 1000, out _);

        var res = GetDynamicTimeZoneInformation(out var current);
        if (res == uint.MaxValue || !string.Equals(current.TimeZoneKeyName, windowsTzId, StringComparison.OrdinalIgnoreCase))
        {
            return (false, current.TimeZoneKeyName, "VERIFICATION_FAILED", "System timezone did not match target after update.");
        }

        return (true, current.TimeZoneKeyName, null, null);
    }

    private static bool TryFindDynamicTimeZone(string windowsTzId, out DYNAMIC_TIME_ZONE_INFORMATION dtzi)
    {
        dtzi = default;
        uint index = 0;
        while (index <= 1000)
        {
            var res = EnumDynamicTimeZoneInformation(index, out var current);
            if (res == ERROR_NO_MORE_ITEMS)
                return false;

            if (res == ERROR_SUCCESS &&
                string.Equals(current.TimeZoneKeyName, windowsTzId, StringComparison.OrdinalIgnoreCase))
            {
                dtzi = current;
                return true;
            }
            index++;
        }
        return false;
    }
}
