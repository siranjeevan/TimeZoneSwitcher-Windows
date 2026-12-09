using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Controls;
using TimeZoneSwitcher.App.ViewModels;
using TimeZoneSwitcher.Infrastructure.Database;

namespace TimeZoneSwitcher.App.Views;

public sealed partial class AboutPage : Page
{
    public AboutPage()
    {
        InitializeComponent();
        var state = App.GetRequiredService<AppStateService>();
        var db = App.GetRequiredService<SqliteDbContext>();

        OsVersionText.Text = $"OS: {Environment.OSVersion.VersionString} ({RuntimeInformation.OSArchitecture})";
        RuntimeText.Text = $"Runtime: {RuntimeInformation.FrameworkDescription}";
        PrivilegeText.Text = $"Direct SeTimeZonePrivilege: {(state.HasDirectPrivilege ? "Available (No UAC needed)" : "Restricted (Uses UAC Elevated Helper)")}";
        CurrentTzText.Text = $"Active Timezone: {state.CurrentSystemTimeZone?.IanaId} -> {state.CurrentSystemTimeZone?.WindowsId}";
        DatabasePathText.Text = $"SQLite Database: {db.DatabasePath}";
    }
}
