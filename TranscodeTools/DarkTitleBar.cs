// ============================================================
// DarkTitleBar.cs
// ------------------------------------------------------------
// The title bar is drawn by Windows, not WPF, so the app's theme
// never reached it: every window's title bar stayed white in dark
// mode (Andy, 2026-12-01: "why is the header white"). Windows 10
// 20H1 and later and Windows 11 draw a dark title bar when the
// window asks for one (DWMWA_USE_IMMERSIVE_DARK_MODE).
//
// Register hooks every window the app opens, app-wide (Andy's
// choice over the boxes only), as it loads. ApplyAll updates the
// windows already open when Windows switches between light and
// dark. On a Windows build without the setting the call fails and
// the title bar stays as Windows draws it.
// ============================================================

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace TranscodeTools;

internal static class DarkTitleBar
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    // 20 on Windows 10 20H1 and later; builds before that used 19.
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE        = 20;
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE = 19;

    // Every Window's Loaded, app-wide. Called once at startup.
    public static void Register() =>
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((sender, _) => Apply((Window)sender)));

    // The windows already open, after a theme switch.
    public static void ApplyAll()
    {
        foreach (Window window in Application.Current.Windows)
            Apply(window);
    }

    private static void Apply(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        int dark = App.IsSystemDarkTheme() ? 1 : 0;
        if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int)) != 0)
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE, ref dark, sizeof(int));
    }
}
