using Avalonia.Controls;
using Avalonia.Interactivity;

namespace PlayFiliSphere.Views.Dialogs;

public partial class CollectionEditDialogView : UserControl
{
    public CollectionEditDialogView()
    {
        InitializeComponent();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        NameBox.Focus();
        NameBox.SelectAll();
    }
}
