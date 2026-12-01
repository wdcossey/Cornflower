using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace Cornflower.Themes.Wp81.DataGrid;

/// <summary>
/// A check box column's CheckBox in its cell, turned on by the plain cell's theme. Two things:
/// <para><b>Fitted to the cell.</b> DataGridCheckBoxColumn puts a CheckBox with no text in each cell, centred, and
/// Wp81's CheckBox (by type) is 168 wide at the least (CheckBoxAndRadioButtonMinWidthSize, a line of text's room), so
/// in a narrower column its box would be drawn left of the cell, over the column before. This gives such a CheckBox no
/// MinWidth, at template priority (as DataGrid sets a cell's theme), over the CheckBox's theme and under a value the app
/// sets on it. A ControlTheme can't style its control's content (no child or descendant selector), and a global style
/// would be checked against every element.</para>
/// <para><b>One tap on the box toggles it</b> (#298, the maintainer's decision). DataGrid edits in two steps: a press
/// on a cell that isn't current only makes it current (and selects its row), and only a press on the current cell
/// starts its edit, where DataGridCheckBoxColumn toggles the box if the press is on the CheckBox (its bounds). So on a
/// phone a box took two taps. Here, a left-button press (a touch's too) that DataGrid has just made the cell current
/// with, on the cell's CheckBox, starts the edit with that press (<see cref="Avalonia.Controls.DataGrid.BeginEdit(RoutedEventArgs)"/>),
/// as the second tap would: the column's own rule then toggles it once, and the edit ends, committing the value to the
/// item, as any check box edit of DataGrid's does (another row, Back, the focus leaving the grid). The edit's focus,
/// which DataGrid gives the cell from code, moves no ScrollViewer round the grid, as no keyboard comes up for a box.
/// A press beside the box, a press on a cell that was already current (DataGrid's own rule), a right click, a press
/// something handled before DataGrid saw it, and a read-only column (DataGrid's BeginEdit refuses it) change
/// nothing.</para>
/// </summary>
internal static class PlainCellCheckBox
{
    /// <summary>Set by a theme: a CheckBox that is the cell's content takes no MinWidth.</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<ContentControl, bool>("IsEnabled", typeof(PlainCellCheckBox));

    // The value each fitted CheckBox holds, to take away when the cell lets it go or is turned off.
    private static readonly ConditionalWeakTable<CheckBox, IDisposable> Fitted = new();

    /// <summary>The press on its way into a cell that wasn't current, unhandled, while it is routed.</summary>
    private static PointerPressedEventArgs? _fresh;

    static PlainCellCheckBox()
    {
        IsEnabledProperty.Changed.AddClassHandler<ContentControl>((cell, change) =>
        {
            Fit(cell, cell.Content);
            if (cell is not DataGridCell gridCell)
                return;
            gridCell.RemoveHandler(InputElement.PointerPressedEvent, OnPressing);
            gridCell.RemoveHandler(InputElement.PointerPressedEvent, OnPressed);
            if (!change.GetNewValue<bool>())
                return;
            // On the way down, before DataGrid's handler (on the cell, bubbling) makes the cell current; and on the
            // way up, after it.
            gridCell.AddHandler(InputElement.PointerPressedEvent, OnPressing, RoutingStrategies.Tunnel, handledEventsToo: true);
            gridCell.AddHandler(InputElement.PointerPressedEvent, OnPressed, RoutingStrategies.Bubble, handledEventsToo: true);
        });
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

    /// <summary>A press coming into a cell: one DataGrid will see, on a cell that isn't current yet.</summary>
    private static void OnPressing(object? sender, PointerPressedEventArgs e) =>
        _fresh = sender is DataGridCell cell && !e.Handled && !IsCurrent(cell) ? e : null;

    /// <summary>
    /// The press DataGrid has seen: if it made the cell current with its left button (or a touch), on its CheckBox,
    /// the edit starts with it, and the column toggles the box.
    /// </summary>
    private static void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        var fresh = ReferenceEquals(_fresh, e);
        _fresh = null;
        if (!fresh || sender is not DataGridCell cell || !IsCurrent(cell) || cell.Content is not CheckBox box || !e.GetCurrentPoint(cell).Properties.IsLeftButtonPressed
            || !new Rect(box.Bounds.Size).Contains(e.GetPosition(box))
            || cell.FindAncestorOfType<Avalonia.Controls.DataGrid>() is not { CurrentColumn: DataGridCheckBoxColumn } grid)
            return;
        // DataGrid focuses the edit's cell from code as the edit starts, which would bring it into view: a tap on a box
        // half off the page would scroll the page, though no keyboard comes up for it. The press keeps the page still,
        // as any press in the grid does (PlainGridKeepsScroll).
        grid.AddHandler(Control.RequestBringIntoViewEvent, KeepStill, RoutingStrategies.Bubble, handledEventsToo: true);
        try
        {
            grid.BeginEdit(e);
        }
        finally
        {
            grid.RemoveHandler(Control.RequestBringIntoViewEvent, KeepStill);
        }
    }

    private static void KeepStill(object? sender, RequestBringIntoViewEventArgs e) => e.Handled = true;

    /// <summary>Whether the cell is the grid's current cell: DataGrid marks it <c>:current</c>.</summary>
    private static bool IsCurrent(DataGridCell cell) => cell.Classes.Contains(":current");

    private static void Release(object? content)
    {
        if (content is CheckBox box && Fitted.TryGetValue(box, out var value))
        {
            Fitted.Remove(box);
            value.Dispose();
        }
    }
}
