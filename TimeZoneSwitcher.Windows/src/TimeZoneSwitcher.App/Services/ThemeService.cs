using Microsoft.UI.Xaml;
using TimeZoneSwitcher.Core.Models;

namespace TimeZoneSwitcher.App.Services;

public sealed class ThemeService
{
    private readonly List<WeakReference<FrameworkElement>> _roots = [];

    public AppThemeMode CurrentTheme { get; private set; } = AppThemeMode.System;

    public void RegisterRoot(FrameworkElement root)
    {
        _roots.Add(new WeakReference<FrameworkElement>(root));
        ApplyToElement(root, CurrentTheme);
    }

    public void ApplyTheme(AppThemeMode mode)
    {
        CurrentTheme = mode;
        for (int i = _roots.Count - 1; i >= 0; i--)
        {
            if (_roots[i].TryGetTarget(out var el))
            {
                ApplyToElement(el, mode);
            }
            else
            {
                _roots.RemoveAt(i);
            }
        }
    }

    private static void ApplyToElement(FrameworkElement element, AppThemeMode mode)
    {
        element.RequestedTheme = mode switch
        {
            AppThemeMode.Light => ElementTheme.Light,
            AppThemeMode.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default
        };
    }
}
