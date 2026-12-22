using Fili.PlaySphere.Translations;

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

    private ITranslations? _language;

    /// <summary>
    /// Called by the navigation service with the UI language whenever the page is shown and when
    /// the language changes under it: text a page builds in code is reread when it differs from
    /// the language the page last showed.
    /// </summary>
    internal void Show(ITranslations language)
    {
        if (_language is not null && !ReferenceEquals(_language, language))
            OnLanguageChanged();
        _language = language;
    }

    /// <summary>
    /// The language changed since the page was last shown. By default every binding rereads;
    /// a page that copied text into a collection or a field rebuilds it here.
    /// </summary>
    protected virtual void OnLanguageChanged() => OnPropertyChanged(string.Empty);

    /// <summary>Called by the navigation service whenever the page becomes visible.</summary>
    public virtual void OnActivated()
    {
    }

    /// <summary>Called by the navigation service when the page stops being visible.</summary>
    public virtual void OnDeactivated()
    {
    }
}
