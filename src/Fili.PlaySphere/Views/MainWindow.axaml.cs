using Avalonia.Controls;
using Fili.PlaySphere.Services;

namespace Fili.PlaySphere.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Make a data-test run unmistakable: it reads and writes an isolated
        // app-data folder, so state seen here is not the normal install's.
        if (AppConfig.IsDataTest)
            Title += " — Data Test";
    }
}