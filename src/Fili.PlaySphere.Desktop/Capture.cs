using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.ViewModels;
using Fili.PlaySphere.Views;

namespace Fili.PlaySphere.Desktop;

/// <summary>
/// Renders each section of the shell to a PNG without a display.
///
/// <para>
/// This exists because the app cannot otherwise be reviewed without a person sitting at it. The
/// obvious alternative — launch it and screenshot the window — needs an interactive session to
/// inject clicks into, and fails outright when there is not one: mouse events go nowhere and
/// SendKeys throws "the operation completed successfully". Driving the view model directly has
/// no such requirement, and gives the same frame every time.
/// </para>
///
/// <para>
/// It matters most when the shared theme moves. Fili.MudAvalonia.Theme keys its control themes by
/// TYPE, so a plain ComboBox or ProgressBar here is restyled by a theme bump with no change to
/// this repo at all — which is exactly the kind of change nobody notices until a screen looks
/// wrong. Run this before and after taking a new version.
/// </para>
///
/// <para>
/// Two requirements that are easy to get wrong: <c>UseHeadlessDrawing = false</c> plus Skia, or
/// every frame comes back blank from the no-op renderer; and a build that loads demo content, so
/// the screens are not empty. Debug_DataTest does the latter.
/// </para>
/// </summary>
internal static class Capture
{
    /// <summary>Every section in the sidebar, by the title MainViewModel knows it as.</summary>
    private static readonly string[] Sections =
    [
        "Home", "Library", "Consoles", "Stores", "Collections",
        "Downloads", "Saves", "Achievements", "Settings",
    ];

    /// <param name="highContrast">Render under the high-contrast palette rather than Arcade Dark.</param>
    /// <param name="width">The window width: 1440 is the wide shell, under 1160 the mini drawer,
    /// under 720 the bottom navigation.</param>
    public static void Run(string outputDirectory, bool highContrast = false, double width = 1440)
    {
        Directory.CreateDirectory(outputDirectory);

        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .WithInterFont()
            .SetupWithoutStarting();

        if (highContrast)
            ThemeManager.ApplyTheme(AppTheme.HighContrast);

        // The same two lines App.OnFrameworkInitializationCompleted runs, minus the desktop
        // lifetime it would attach a real window to.
        var model = new MainViewModel();
        var view = new MainView { DataContext = model };

        var window = new Window
        {
            Content = view,
            Width = width,
            Height = 900,
        };

        window.Show();
        Dispatcher.UIThread.RunJobs();

        foreach (var section in Sections)
        {
            model.OpenSectionByTitle(section);

            // Two passes: the first builds the section's templates, the second lets the styles
            // those templates triggered settle before the frame is taken.
            for (var i = 0; i < 2; i++)
            {
                Dispatcher.UIThread.RunJobs();
                window.Measure(new Size(window.Width, window.Height));
                window.Arrange(new Rect(0, 0, window.Width, window.Height));
                Dispatcher.UIThread.RunJobs();
            }

            var path = Path.Combine(outputDirectory, $"{section.ToLowerInvariant()}.png");

            using var frame = window.CaptureRenderedFrame();
            frame?.Save(path, PngBitmapEncoderOptions.Default);

            Console.WriteLine(path);
        }

        window.Close();
    }
}
