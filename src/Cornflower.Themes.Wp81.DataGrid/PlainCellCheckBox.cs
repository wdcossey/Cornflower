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
/// phone a box took two taps. Here, a left-button press (a touch's or a pen's too) with no modifier key, that DataGrid
/// has just made the cell current with, on the cell's CheckBox, starts the edit with that press
/// (<see cref="Avalonia.Controls.DataGrid.BeginEdit(RoutedEventArgs)"/>), as the second tap would: the column's own
/// rule then toggles it once, and the edit ends, committing the value to the item, as any check box edit of DataGrid's
/// does (another row, Back, the focus leaving the grid). A mouse's press starts it at once, as DataGrid's own; a
/// touch's or a pen's only once it is a tap (<see cref="InputElement.TappedEvent"/>, still on the box), so a finger
/// that starts a pan on a box toggles nothing. The edit's cell is focused if it hasn't the focus (a grid that is no
/// tab stop), as DataGrid focuses its own press's edit; that focus, in the press's or the release's routing, moves no
/// ScrollViewer round the grid (PlainGridKeepsScroll), as no keyboard comes up for a box. A press beside the box, a press on a cell that was
/// already current (DataGrid's own rule), a right click, a Ctrl or Shift click (a selection), a press something
/// handled before DataGrid saw it, and a read-only column (DataGrid's BeginEdit refuses it) change nothing.</para>
/// </summary>
internal static class PlainCellCheckBox
{
    /// <summary>Set by a theme: a CheckBox that is the cell's content takes no MinWidth.</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<ContentControl, bool>("IsEnabled", typeof(PlainCellCheckBox));

    // The value each fitted CheckBox holds, to take away when the cell lets it go or is turned off.
    private static readonly ConditionalWeakTable<CheckBox, IDisposable> Fitted = new();

    /// <summary>
    /// The press on its way into each cell that wasn't current, while it is routed, and then, for a touch or a pen
    /// whose press is the box's, until its tap. A cell's next press replaces it.
    /// </summary>
    private static readonly ConditionalWeakTable<DataGridCell, PointerPressedEventArgs> Pressed = new();

    static PlainCellCheckBox()
    {
        IsEnabledProperty.Changed.AddClassHandler<ContentControl>((cell, change) =>
        {
            Fit(cell, cell.Content);
            if (cell is not DataGridCell gridCell)
                return;
            gridCell.RemoveHandler(InputElement.PointerPressedEvent, OnPressing);
            gridCell.RemoveHandler(InputElement.PointerPressedEvent, OnPressed);
            gridCell.RemoveHandler(InputElement.TappedEvent, OnTapped);
            Pressed.Remove(gridCell);
            if (!change.GetNewValue<bool>())
                return;
            // On the way down, before DataGrid's handler (on the cell, bubbling) makes the cell current; and on the
            // way up, after it.
            gridCell.AddHandler(InputElement.PointerPressedEvent, OnPressing, RoutingStrategies.Tunnel, handledEventsToo: true);
            gridCell.AddHandler(InputElement.PointerPressedEvent, OnPressed, RoutingStrategies.Bubble, handledEventsToo: true);
            gridCell.AddHandler(InputElement.TappedEvent, OnTapped, RoutingStrategies.Bubble, handledEventsToo: true);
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

    /// <summary>A press coming into a cell that isn't current yet (one DataGrid handles no other way, or not at all).</summary>
    private static void OnPressing(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not DataGridCell cell)
            return;
        Pressed.Remove(cell);
        if (!IsCurrent(cell))
            Pressed.Add(cell, e);
    }

    /// <summary>
    /// The press DataGrid has seen: if it made the cell current with its left button (or a touch), with no modifier
    /// key, on its CheckBox, the edit starts with it (a mouse's now, a touch's or a pen's at its tap).
    /// </summary>
    private static void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not DataGridCell cell || !Pressed.TryGetValue(cell, out var pressed) || !ReferenceEquals(pressed, e))
            return;
        Pressed.Remove(cell);
        if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta | KeyModifiers.Shift)) != 0
            || !e.GetCurrentPoint(cell).Properties.IsLeftButtonPressed || BoxOf(cell, e) is not { } grid)
            return;
        if (e.Pointer.Type == PointerType.Mouse)
            Start(grid, cell, e);
        else
            Pressed.Add(cell, e);
    }

    /// <summary>A touch's or a pen's tap after its press on the box: no pan took it, and it is still on the box.</summary>
    private static void OnTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not DataGridCell cell || !Pressed.TryGetValue(cell, out var press))
            return;
        Pressed.Remove(cell);
        if (BoxOf(cell, e) is { } grid)
            Start(grid, cell, press);
    }

    /// <summary>The cell's grid, if the cell is its current check box cell and the pointer is on the cell's CheckBox.</summary>
    private static Avalonia.Controls.DataGrid? BoxOf(DataGridCell cell, RoutedEventArgs e) =>
        IsCurrent(cell) && cell.Content is CheckBox box
        && new Rect(box.Bounds.Size).Contains(e switch
        {
            PointerEventArgs pointer => pointer.GetPosition(box),
            TappedEventArgs tap => tap.GetPosition(box),
            _ => new Point(double.NaN, double.NaN),
        })
        && cell.FindAncestorOfType<Avalonia.Controls.DataGrid>() is { CurrentColumn: DataGridCheckBoxColumn } grid
            ? grid
            : null;

    /// <summary>
    /// The cell's edit started with the press, so the column toggles the box. Its focus moves no ScrollViewer round the
    /// grid: it comes in the press's routing (a mouse's) or the release's (a touch's tap), whose focus
    /// PlainGridKeepsScroll already keeps the page still for.
    /// </summary>
    private static void Start(Avalonia.Controls.DataGrid grid, DataGridCell cell, PointerPressedEventArgs press)
    {
        // DataGrid focuses the edit only in a grid that has the focus (its own press focuses it, and the cell, after).
        if (grid.BeginEdit(press) && !cell.IsKeyboardFocusWithin)
            cell.Focus();
    }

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
