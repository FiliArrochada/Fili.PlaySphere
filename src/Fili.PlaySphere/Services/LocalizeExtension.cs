using System;
using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace Fili.PlaySphere.Services;

/// <summary>Binds a property to one localized string: <c>Text="{loc:Localize Common_Play}"</c>.</summary>
/// <remarks>
/// Shorthand for <c>{Binding Current.Common_Play, Source={x:Static loc:Localizer.Instance}}</c>,
/// a reflection binding with its own source, so it works inside compiled-binding views and item
/// templates alike. The key is a string, so a typo is not a compile error;
/// <c>LocalizationTests</c> closes that gap by reading every AXAML file and failing on a key that
/// is not a member of <c>IMessages</c>.
/// </remarks>
public sealed class LocalizeExtension : MarkupExtension
{
    public LocalizeExtension()
    {
    }

    public LocalizeExtension(string key) => Key = key;

    /// <summary>A member name on <c>IMessages</c>, e.g. <c>Common_Play</c>.</summary>
    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new ReflectionBinding($"Current.{Key}")
        {
            Source = Localizer.Instance,
            Mode = BindingMode.OneWay,
        };
}
