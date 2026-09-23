using System;
using Avalonia;

namespace Fili.PlaySphere.Desktop;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        // dotnet run --project ... -c Debug_DataTest -- --capture <dir>
        //
        // Renders every section to PNG without a display, for reviewing the UI - and in
        // particular for diffing it across a bump of the shared theme, which restyles controls
        // here without this repo changing at all. See Capture.cs.
        var capture = Array.IndexOf(args, "--capture");
        if (capture >= 0)
        {
            Capture.Run(capture + 1 < args.Length ? args[capture + 1] : "screenshots");
            return;
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
