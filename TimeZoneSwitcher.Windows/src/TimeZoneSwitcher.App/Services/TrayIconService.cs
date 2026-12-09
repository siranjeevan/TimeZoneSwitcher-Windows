using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace TimeZoneSwitcher.App.Services;

/// <summary>
/// Native Windows Shell_NotifyIconW system tray integration with theme-aware monochrome icons,
/// left-click popup, double-click dashboard restore, TrackPopupMenuEx right-click menu, and clean disposal.
/// </summary>
public sealed class TrayIconService : IDisposable
{
    private const int WM_NULL = 0x0000;
    private const int WM_USER = 0x0400;
    private const int WM_TRAYICON = WM_USER + 42;
    private const int WM_LBUTTONUP = 0x0202;
    private const int WM_LBUTTONDBLCLK = 0x0203;
    private const int WM_RBUTTONUP = 0x0205;
    private const int WM_CONTEXTMENU = 0x007B;

    private const uint NIM_ADD = 0x00000000;
    private const uint NIM_MODIFY = 0x00000001;
    private const uint NIM_DELETE = 0x00000002;
    private const uint NIM_SETVERSION = 0x00000004;
    private const uint NOTIFYICON_VERSION_4 = 4;

    private const uint NIF_MESSAGE = 0x00000001;
    private const uint NIF_ICON = 0x00000002;
    private const uint NIF_TIP = 0x00000004;

    private const uint IMAGE_ICON = 1;
    private const uint LR_LOADFROMFILE = 0x00000010;
    private const uint LR_DEFAULTSIZE = 0x00000040;

    private const uint TPM_RIGHTBUTTON = 0x0002;
    private const uint TPM_RIGHTALIGN = 0x0008;
    private const uint TPM_BOTTOMALIGN = 0x0020;
    private const uint TPM_RETURNCMD = 0x0100;

    private const uint MF_STRING = 0x00000000;
    private const uint MF_SEPARATOR = 0x00000800;
    private const uint MF_GRAYED = 0x00000001;

    private const int CMD_OPEN_DASHBOARD = 1001;
    private const int CMD_OPEN_POPUP = 1002;
    private const int CMD_EXIT = 1099;

    private readonly ILogger<TrayIconService> _logger;
    private IntPtr _hwnd;
    private IntPtr _hIcon;
    private WndProcDelegate? _wndProc;
    private string _statusLabel = "TimeZone Switcher";
    private bool _disposed;

    public event EventHandler? LeftClick;
    public event EventHandler? OpenDashboardRequested;
    public event EventHandler? ExitRequested;

    public TrayIconService(ILogger<TrayIconService> logger)
    {
        _logger = logger;
    }

    public void Initialize()
    {
        if (_hwnd != IntPtr.Zero)
            return;

        _wndProc = WindowProc;

        var className = $"TimeZoneSwitcher_Tray_{Guid.NewGuid():N}";
        var wc = new WNDCLASSEXW
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEXW>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc),
            hInstance = GetModuleHandleW(null),
            lpszClassName = className
        };

        RegisterClassExW(ref wc);

        _hwnd = CreateWindowExW(
            0,
            className,
            "TimeZoneSwitcherTrayHost",
            0,
            0, 0, 0, 0,
            IntPtr.Zero,
            IntPtr.Zero,
            wc.hInstance,
            IntPtr.Zero);

        var iconPath = ResolveThemeTrayIconPath();
        if (File.Exists(iconPath))
        {
            _hIcon = LoadImageW(IntPtr.Zero, iconPath, IMAGE_ICON, 0, 0, LR_LOADFROMFILE | LR_DEFAULTSIZE);
        }

        var nid = CreateNotifyIconData();
        nid.uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP;
        nid.uCallbackMessage = WM_TRAYICON;
        nid.hIcon = _hIcon;
        nid.szTip = "TimeZone Switcher";

        if (!Shell_NotifyIconW(NIM_ADD, ref nid))
        {
            _logger.LogWarning("Shell_NotifyIconW(NIM_ADD) failed.");
            return;
        }

        nid.uVersion = NOTIFYICON_VERSION_4;
        Shell_NotifyIconW(NIM_SETVERSION, ref nid);
    }

    public void UpdateTooltip(string tooltipText, string statusLabel)
    {
        _statusLabel = statusLabel;
        if (_hwnd == IntPtr.Zero)
            return;

        var nid = CreateNotifyIconData();
        nid.uFlags = NIF_TIP;
        nid.szTip = tooltipText.Length > 127 ? tooltipText[..127] : tooltipText;
        Shell_NotifyIconW(NIM_MODIFY, ref nid);
    }

    private static string ResolveThemeTrayIconPath()
    {
        var useLightTaskbar = false;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", writable: false);
            var val = key?.GetValue("SystemUsesLightTheme");
            if (val is int intVal && intVal == 1)
                useLightTaskbar = true;
        }
        catch
        {
            // Default to dark taskbar icon (white silhouette)
        }

        var fileName = useLightTaskbar ? "TrayIcon-Black.ico" : "TrayIcon-White.ico";
        var candidate = Path.Combine(AppContext.BaseDirectory, "Assets", fileName);
        if (File.Exists(candidate))
            return candidate;

        return Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
    }

    private IntPtr WindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WM_TRAYICON)
        {
            var eventCode = (int)(lParam.ToInt64() & 0xFFFF);
            if (eventCode == WM_LBUTTONUP)
            {
                LeftClick?.Invoke(this, EventArgs.Empty);
            }
            else if (eventCode == WM_LBUTTONDBLCLK)
            {
                OpenDashboardRequested?.Invoke(this, EventArgs.Empty);
            }
            else if (eventCode is WM_RBUTTONUP or WM_CONTEXTMENU)
            {
                ShowContextMenu();
            }
            return IntPtr.Zero;
        }

        return DefWindowProcW(hwnd, msg, wParam, lParam);
    }

    private void ShowContextMenu()
    {
        var hMenu = CreatePopupMenu();
        if (hMenu == IntPtr.Zero)
            return;

        try
        {
            AppendMenuW(hMenu, MF_STRING | MF_GRAYED, 0, _statusLabel);
            AppendMenuW(hMenu, MF_SEPARATOR, 0, null);
            AppendMenuW(hMenu, MF_STRING, CMD_OPEN_POPUP, "Quick Switcher");
            AppendMenuW(hMenu, MF_STRING, CMD_OPEN_DASHBOARD, "Open Dashboard");
            AppendMenuW(hMenu, MF_SEPARATOR, 0, null);
            AppendMenuW(hMenu, MF_STRING, CMD_EXIT, "Exit TimeZone Switcher");

            GetCursorPos(out var pt);
            SetForegroundWindow(_hwnd);

            var selected = TrackPopupMenuEx(
                hMenu,
                TPM_RIGHTALIGN | TPM_BOTTOMALIGN | TPM_RETURNCMD | TPM_RIGHTBUTTON,
                pt.X,
                pt.Y,
                _hwnd,
                IntPtr.Zero);

            PostMessageW(_hwnd, WM_NULL, IntPtr.Zero, IntPtr.Zero);

            if (selected != 0)
            {
                HandleMenuCommand((int)selected);
            }
        }
        finally
        {
            DestroyMenu(hMenu);
        }
    }

    private void HandleMenuCommand(int cmdId)
    {
        switch (cmdId)
        {
            case CMD_OPEN_POPUP:
                LeftClick?.Invoke(this, EventArgs.Empty);
                break;
            case CMD_OPEN_DASHBOARD:
                OpenDashboardRequested?.Invoke(this, EventArgs.Empty);
                break;
            case CMD_EXIT:
                ExitRequested?.Invoke(this, EventArgs.Empty);
                break;
        }
    }

    private NOTIFYICONDATAW CreateNotifyIconData() => new()
    {
        cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
        hWnd = _hwnd,
        uID = 1
    };

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        if (_hwnd != IntPtr.Zero)
        {
            var nid = CreateNotifyIconData();
            Shell_NotifyIconW(NIM_DELETE, ref nid);
            DestroyWindow(_hwnd);
            _hwnd = IntPtr.Zero;
        }

        if (_hIcon != IntPtr.Zero)
        {
            DestroyIcon(_hIcon);
            _hIcon = IntPtr.Zero;
        }
    }

    private delegate IntPtr WndProcDelegate(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASSEXW
    {
        public uint cbSize;
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATAW
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public uint uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandleW(string? lpModuleName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern ushort RegisterClassExW(ref WNDCLASSEXW lpwcx);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateWindowExW(
        uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle,
        int x, int y, int nWidth, int nHeight, IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

    [DllImport("user32.dll")]
    private static extern IntPtr DefWindowProcW(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyWindow(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadImageW(IntPtr hInst, string name, uint type, int cx, int cy, uint fuLoad);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Shell_NotifyIconW(uint dwMessage, ref NOTIFYICONDATAW lpData);

    [DllImport("user32.dll")]
    private static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AppendMenuW(IntPtr hMenu, uint uFlags, uint uIDNewItem, string? lpNewItem);

    [DllImport("user32.dll")]
    private static extern uint TrackPopupMenuEx(IntPtr hMenu, uint fuFlags, int x, int y, IntPtr hwnd, IntPtr lptpm);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessageW(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyMenu(IntPtr hMenu);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
}
