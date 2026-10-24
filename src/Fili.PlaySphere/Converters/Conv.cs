using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Fili.PlaySphere.Converters;

/// <summary>Small shared value converters, exposed as statics for x:Static use.</summary>
public static class Conv
{
    /// <summary>Resource key ("IconTrophy") → StreamGeometry from Icons.axaml.</summary>
    public static readonly IValueConverter Icon = new FuncValueConverter<string?, StreamGeometry?>(key =>
    {
        if (string.IsNullOrEmpty(key) || Application.Current == null)
            return null;
        Application.Current.TryGetResource(key, null, out var value);
        return value as StreamGeometry;
    });

    public static readonly IValueConverter Percent = new FuncValueConverter<double, string>(v => $"{v:0}%");

    /// <summary>0–5 rating → filled/empty star string.</summary>
    public static readonly IValueConverter Stars = new FuncValueConverter<int, string>(r =>
    {
        var clamped = Math.Clamp(r, 0, 5);
        return new string('★', clamped) + new string('☆', 5 - clamped);
    });

    public static readonly IValueConverter HasItems = new FuncValueConverter<int, bool>(count => count > 0);
    public static readonly IValueConverter IsZero = new FuncValueConverter<int, bool>(count => count == 0);

    /// <summary>
    /// A count → a MudBadge's content: the count, or null (which hides the badge) at zero. The
    /// theme's badge shows any non-null Header and reads an int over 99 as "99+".
    /// </summary>
    public static readonly IValueConverter BadgeCount = new FuncValueConverter<int, object?>(count => count > 0 ? count : null);

    /// <summary>A badge's text → its content, null (hidden) when there is none.</summary>
    public static readonly IValueConverter BadgeText =
        new FuncValueConverter<string?, object?>(text => string.IsNullOrEmpty(text) ? null : text);

    public static readonly IValueConverter IsFailedState =
        new FuncValueConverter<Models.InstallState, bool>(s => s == Models.InstallState.Failed);

    /// <summary>Rating (value) vs star index (parameter "1".."5") → filled or hollow star.</summary>
    public static readonly IValueConverter RatingStar = new RatingStarConverter();

    private sealed class RatingStarConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        {
            var rating = value is int i ? i : 0;
            var star = int.TryParse(parameter as string, out var p) ? p : 0;
            return rating >= star ? "★" : "☆";
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
