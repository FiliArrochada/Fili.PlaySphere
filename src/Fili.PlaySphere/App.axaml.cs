using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.ViewModels;
using Fili.PlaySphere.ViewModels.Dialogs;
using Fili.PlaySphere.Views;

namespace Fili.PlaySphere;

public partial class App : Application
{
    private AppServices? _services;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        _services = new AppServices();
        AppCommands.Initialize(_services);
        ThemeManager.Initialize(this);

        var mainViewModel = new MainViewModel(_services);
        AppCommands.AttachShell(mainViewModel);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = mainViewModel
            };
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime singleViewFactoryApplicationLifetime)
        {
            singleViewFactoryApplicationLifetime.MainViewFactory = () => new MainView { DataContext = mainViewModel };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = new MainView
            {
                DataContext = mainViewModel
            };
        }

        // Mock first-launch welcome overlay (fire and forget).
        if (Environment.GetEnvironmentVariable("PFS_SKIP_WELCOME") is not { Length: > 0 })
            _ = _services.Dialogs.ShowAsync(new WelcomeDialogViewModel());

        base.OnFrameworkInitializationCompleted();
    }
}
