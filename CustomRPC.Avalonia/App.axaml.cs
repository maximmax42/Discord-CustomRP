using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using CustomRPC.Properties;

namespace CustomRPC.Avalonia;

public class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        // darkMode setting -> ThemeVariant switch at startup (parity with the net48 app's
        // dark mode). Default is True (see Settings.Designer.cs), so the shell opens dark.
        RequestedThemeVariant = Settings.Default.darkMode ? ThemeVariant.Dark : ThemeVariant.Light;

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
