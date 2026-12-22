using System.Globalization;
using Avalonia;
using Avalonia.Headless;
using Fili.PlaySphere.UnitTests;

// The real application, headless: App.axaml loads the theme and the palettes exactly as the
// heads do, so a test measures what the app renders. Skia draws the frames, so a test can read
// the pixels a state paints instead of the theme's template parts.
[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]
// One application for the whole run; per-test isolation tears the app down after every dispatch.
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]

namespace Fili.PlaySphere.UnitTests;

public class TestAppBuilder
{
    /// <summary>
    /// The app follows the OS language when config.json names none, so the run fixes it: tests
    /// read the English text whatever language the machine running them has.
    /// </summary>
    public static AppBuilder BuildAvaloniaApp()
    {
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-GB");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-GB");
        return AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .WithInterFont();
    }
}

/// <summary>
/// Runs a test body on the headless UI thread. Avalonia.Headless.XUnit's [AvaloniaFact] does
/// this for xunit v2 only, so the session is driven directly.
/// </summary>
public static class UiThread
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(TestAppBuilder).Assembly);

    public static Task RunAsync(Action action) => Session.Dispatch(action, CancellationToken.None);
}
