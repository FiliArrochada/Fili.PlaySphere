using Android.App;
using Android.Content.PM;
using Avalonia;
using Avalonia.Android;

namespace Fili.PlaySphere.Android;

[Activity(
    Label = "FiliPlaySphere.Android",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/fili_icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
}
