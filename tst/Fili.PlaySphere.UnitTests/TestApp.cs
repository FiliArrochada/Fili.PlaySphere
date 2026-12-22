using System.Globalization;
using Avalonia;
using Avalonia.Headless;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Stores;
using Fili.PlaySphere.Streaming;
using Fili.PlaySphere.UnitTests;
using Fili.PlaySphere.ViewModels;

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

        // No store finds the games installed on the machine running the tests: the screens show the same everywhere.
        var nowhere = Path.Combine(Path.GetTempPath(), "playsphere-no-stores");
        StoreService.CreateBackends = _ => new IStoreBackend[]
        {
            new SteamBackend(nowhere),
            new LegendaryBackend(nowhere, binaryOverride: "legendary"),
            new GogBackend(Array.Empty<string>()),
            new NileBackend(nowhere, binaryOverride: "nile"),
        };
        // Play time is kept apart from this machine's own, and nothing running here is ever timed.
        StoreService.CreatePlayTime = () => new PlayTimeStore(Path.Combine(Path.GetTempPath(), "playsphere-tests-playtime"));
        StoreService.CreateWatcher = () => new GameProcessWatcher(() => Array.Empty<string>());
        // The Streaming page never sees this machine's pairings.
        StreamingViewModel.CreateHosts = () => new PairedHosts(Path.Combine(Path.GetTempPath(), "playsphere-tests-streaming"));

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

    /// <summary>For an async body: awaited, so its failure is this test's and not a later one's.</summary>
    public static Task RunAsync(Func<Task> action) => Session.Dispatch(async () =>
    {
        await action();
        return true;
    }, CancellationToken.None);
}
