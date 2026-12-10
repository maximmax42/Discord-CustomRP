using System;
using Avalonia;

namespace CustomRPC.Avalonia;

internal static class Program
{
    // Standard Avalonia desktop entry point. NOTE: no single-instance mutex yet —
    // that is a later batch (same as the net48 app's mutex).
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    // For design-time XAML previewer support.
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UsePlatformDetect()
        .LogToTrace();
}
