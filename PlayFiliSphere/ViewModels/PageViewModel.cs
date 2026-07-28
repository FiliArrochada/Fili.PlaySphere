namespace PlayFiliSphere.ViewModels;

/// <summary>Base class for every navigable page.</summary>
public abstract class PageViewModel : ViewModelBase
{
    public abstract string Title { get; }

    /// <summary>Called by the navigation service whenever the page becomes visible.</summary>
    public virtual void OnActivated()
    {
    }
}
