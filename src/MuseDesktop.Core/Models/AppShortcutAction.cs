namespace MuseDesktop.Core.Models;

// Aksi pintasan keyboard tingkat aplikasi yang bekerja baik saat fokus di shell Avalonia maupun di dalam WebView2.
public enum AppShortcutAction
{
    SelectPrimaryPane,
    SelectSecondaryPane,
    ToggleSplit,
    Reload,
    ToggleLiveLogs,
    Exit
}
