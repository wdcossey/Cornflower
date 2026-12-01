using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;

namespace Cornflower.Themes.Wp81.DataGrid;

/// <summary>
/// A check box column's CheckBox fitted to its cell: DataGridCheckBoxColumn puts a CheckBox with no text in each cell,
/// centred, and Wp81's CheckBox (by type) is 168 wide at the least (CheckBoxAndRadioButtonMinWidthSize, a line of
/// text's room), so in a narrower column its box would be drawn left of the cell, over the column before. Turned on by
/// the plain cell's theme, this gives such a CheckBox no MinWidth, at template priority (as DataGrid sets a cell's
/// theme), over the CheckBox's theme and under a value the app sets on it. A ControlTheme can't style its control's
/// content (no child or descendant selector), and a global style would be checked against every element.
/// </summary>
internal static class PlainCellCheckBox
{
    /// <summary>Set by a theme: a CheckBox that is the cell's content takes no MinWidth.</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<ContentControl, bool>("IsEnabled", typeof(PlainCellCheckBox));

    // The value each fitted CheckBox holds, to take away when the cell lets it go or is turned off.
    private static readonly ConditionalWeakTable<CheckBox, IDisposable> Fitted = new();

    static PlainCellCheckBox()
    {
        IsEnabledProperty.Changed.AddClassHandler<ContentControl>((cell, _) => Fit(cell, cell.Content));
        ContentControl.ContentProperty.Changed.AddClassHandler<ContentControl>((cell, change) =>
        {
            Release(change.OldValue);
            Fit(cell, change.NewValue);
        });
    }

    public static bool GetIsEnabled(ContentControl cell) => cell.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(ContentControl cell, bool value) => cell.SetValue(IsEnabledProperty, value);

    private static void Fit(ContentControl cell, object? content)
    {
        if (content is not CheckBox box)
            return;
        Release(box);
        if (GetIsEnabled(cell) && box.SetValue(Layoutable.MinWidthProperty, 0d, BindingPriority.Template) is { } value)
            Fitted.Add(box, value);
    }

    private static void Release(object? content)
    {
        if (content is CheckBox box && Fitted.TryGetValue(box, out var value))
        {
            Fitted.Remove(box);
            value.Dispose();
        }
    }
}
