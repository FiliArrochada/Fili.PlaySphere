using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Fili.PlaySphere.Views;

public partial class SearchView : UserControl
{
    public SearchView()
    {
        InitializeComponent();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        // Put the caret straight into the search box when the page opens.
        SearchBox.Focus();
    }
}
