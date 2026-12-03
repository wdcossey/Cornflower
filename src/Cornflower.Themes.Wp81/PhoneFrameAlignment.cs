using System.Globalization;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Layout;

namespace Cornflower.Themes.Wp81;

/// <summary>
/// The content alignments of a control wearing the ContentControl theme by type, from the control itself (#307): the
/// phone's ContentControl's, Left and Top, but for Avalonia's <see cref="PageNavigationHost"/>, an app's root page host,
/// which is the phone's Frame and stretches its content (<c>frame.json</c>). The host takes <see cref="ContentControl"/>
/// as its style key, and a selector's type (<c>:is()</c> too) is matched against the style key, so no selector tells it
/// apart: the theme's setters bind the control to these instead, so the value stays the theme's, below an app's own and
/// its styles.
/// </summary>
internal sealed class PhoneFrameAlignment : IValueConverter
{
    public static readonly PhoneFrameAlignment Horizontal = new(HorizontalAlignment.Left, HorizontalAlignment.Stretch);

    public static readonly PhoneFrameAlignment Vertical = new(VerticalAlignment.Top, VerticalAlignment.Stretch);

    private readonly object _content;
    private readonly object _frame;

    private PhoneFrameAlignment(object content, object frame)
    {
        _content = content;
        _frame = frame;
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is PageNavigationHost ? _frame : _content;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
