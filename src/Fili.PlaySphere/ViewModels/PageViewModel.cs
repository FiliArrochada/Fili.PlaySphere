namespace Fili.PlaySphere.ViewModels;

/// <summary>Base class for every navigable page.</summary>
public abstract class PageViewModel : ViewModelBase
{
    public abstract string Title { get; }

    /// <summary>
    /// How far down the page was scrolled when it was last left, so a section or a page gone
    /// back to opens where it was. The shell writes and reads it.
    /// </summary>
    public double ScrollOffset { get; set; }

    /// <summary>Called by the navigation service whenever the page becomes visible.</summary>
    public virtual void OnActivated()
    {
    }

    /// <summary>Called by the navigation service when the page stops being visible.</summary>
    public virtual void OnDeactivated()
    {
    }
}
