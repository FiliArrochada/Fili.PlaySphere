using System.Windows.Input;

namespace Fili.PlaySphere.ViewModels;

/// <summary>
/// A sidebar row that runs a command rather than opening a section (Play a ROM, the community
/// links, Quit). It is never the active link: the drawer's selection always shows the section
/// on screen.
/// </summary>
public sealed class SidebarAction
{
    public SidebarAction(string title, string iconKey, string toolTip, ICommand command, object? parameter = null)
    {
        Title = title;
        IconKey = iconKey;
        ToolTip = toolTip;
        Command = command;
        Parameter = parameter;
    }

    public string Title { get; }
    public string IconKey { get; }
    public string ToolTip { get; }
    public ICommand Command { get; }
    public object? Parameter { get; }

    public void Execute()
    {
        if (Command.CanExecute(Parameter))
            Command.Execute(Parameter);
    }
}
