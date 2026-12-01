using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Cornflower.Controls;

namespace Cornflower.Themes.Wp81.DataGrid;

/// <summary>
/// A cell's edit on a phone (#290, #297). Turned on by the plain grid's theme, three things:
/// <para><b>A tap that starts an edit leaves the edit's box focused.</b> DataGrid starts an edit as a press on the
/// current cell comes in, swaps the cell's text for its editing element and focuses that from code. For a mouse,
/// Avalonia focuses what a press lands on before the press reaches the cell, so the box keeps the focus; for a touch or
/// a pen it focuses on the release instead, from the element the pointer is captured to (or the release's source),
/// and the press's capture moved, as the cell's text left the tree, to the cell's presenter, so the release took the
/// focus back from the box to the cell. On Android the keyboard came up with the box's focus and went with it at once,
/// and a third tap, in the box, was needed. So when a press (any pointer's) starts an edit, it is captured to what the edit
/// focused: the release's focus stays where the edit put it, and the keyboard stays up, as for a tap on any
/// TextBox. (Under a mouse the release focuses nothing, so that capture changes nothing there.) An edit started from
/// the keyboard or code is left alone.</para>
/// <para><b>The row an edit starts in stands still.</b> The row's tilt (the plain row's press) is put at rest as the
/// edit starts, so a tap that edits a cell doesn't tilt its row, as a tap on a TextBox tilts nothing. The keyboard comes
/// up with the box's focus while the press's tilt would still be showing, and Wp81's keyboard pan reads the box's place
/// as the keyboard comes, through the tilt, which sinks the row towards its middle: once the tilt had eased back, the
/// box was lower than the pan had moved the page for, and its caret's line ended cut by the keyboard's top (#297). Put
/// at rest by turning the tilt off and on again, at animation priority over the theme's and an app's values, so they
/// stand after; the next press tilts the row again. Only for an edit whose focused element is a TextBox, which the
/// keyboard comes up for: a check box's edit, or a template column's picker, raises no keyboard and keeps the
/// press's tilt, the only sign of the press there. An edit started from the keyboard or code has no press, and a row
/// still returning from an earlier tap is put at rest too.</para>
/// <para><b>Back while a cell is edited ends the edit and is taken.</b> Back while a TextBox of Wp81's has the focus is
/// already taken by Wp81's keyboard pan, which takes the box's focus: DataGrid then commits a bound column's edit, as
/// for any focus leaving the grid, and this commits a template column's, which DataGrid leaves open. Back while the edit is in progress with the focus elsewhere in the grid (a template column's
/// editing element that takes no focus, or the cell) would otherwise go on to the page and leave it mid-edit: this
/// commits the edit instead (or, if the app's validation won't let it commit, cancels it), and takes Back, so the page stays. A class handler on
/// <see cref="TopLevel.BackRequestedEvent"/>, which runs before the page's own (an instance handler) and, for a handled
/// Back, not at all, so an open popup's Back is the popup's.</para>
/// </summary>
internal static class PlainCellEdit
{
    /// <summary>Set by a theme: a tap's edit keeps its focus, its row stands still, and Back while editing ends the edit.</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<Avalonia.Controls.DataGrid, bool>("IsEnabled", typeof(PlainCellEdit));

    static PlainCellEdit()
    {
        IsEnabledProperty.Changed.AddClassHandler<Avalonia.Controls.DataGrid>((grid, change) =>
        {
            grid.PreparingCellForEdit -= OnPreparingCellForEdit;
            grid.RemoveHandler(InputElement.LostFocusEvent, OnLostFocus);
            if (!change.GetNewValue<bool>())
                return;
            grid.PreparingCellForEdit += OnPreparingCellForEdit;
            // After DataGrid's own LostFocus, which commits a bound column's edit.
            grid.AddHandler(InputElement.LostFocusEvent, OnLostFocus, RoutingStrategies.Bubble, handledEventsToo: true);
        });
        TopLevel.BackRequestedEvent.AddClassHandler<TopLevel>(OnBackRequested);
    }

    public static bool GetIsEnabled(Avalonia.Controls.DataGrid grid) => grid.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(Avalonia.Controls.DataGrid grid, bool value) => grid.SetValue(IsEnabledProperty, value);

    private static void OnPreparingCellForEdit(object? sender, DataGridPreparingCellForEditEventArgs e)
    {
        // The row at rest, at once: in a press, before a frame shows it tilted. Only for an edit in a text box, which
        // the keyboard comes up for; a check box's edit, or a picker's, keeps the press's tilt.
        if (Tilt.GetIsEnabled(e.Row) && EditsText(e))
            e.Row.SetValue(Tilt.IsEnabledProperty, false, BindingPriority.Animation)?.Dispose();
        // The press goes on in what the edit focused (the TextBox; the cell, which DataGrid focuses first, for an
        // element that takes no focus).
        if (e.EditingEventArgs is PointerPressedEventArgs press
            && TopLevel.GetTopLevel(e.EditingElement)?.FocusManager?.GetFocusedElement() is { } focused)
            press.Pointer.Capture(focused);
    }

    /// <summary>
    /// Whether the edit is in a text box: whether what the edit focused (DataGrid focuses the editing element, or the
    /// cell for one that takes no focus) is a TextBox, the one thing the keyboard comes up for and the pan moves for.
    /// </summary>
    private static bool EditsText(DataGridPreparingCellForEditEventArgs e) =>
        TopLevel.GetTopLevel(e.EditingElement)?.FocusManager?.GetFocusedElement() is TextBox;

    private static void OnBackRequested(TopLevel top, RoutedEventArgs e)
    {
        if (e.Handled || top.FocusManager?.GetFocusedElement() is not Visual focused)
            return;
        var grid = focused as Avalonia.Controls.DataGrid ?? focused.FindAncestorOfType<Avalonia.Controls.DataGrid>();
        if (grid is null || !GetIsEnabled(grid) || !IsEditing(grid))
            return;
        EndEdit(grid);
        e.Handled = true;
    }

    /// <summary>
    /// The focus gone from the grid to nothing (Wp81's keyboard pan's Back, or the keyboard going down) while a cell is
    /// edited: DataGrid commits a bound column's edit as the focus leaves, but leaves a template column's open (its
    /// editor may have a popup of its own), and then no Back would reach it. With the focus nowhere, no popup has it.
    /// </summary>
    private static void OnLostFocus(object? sender, RoutedEventArgs e)
    {
        if (sender is Avalonia.Controls.DataGrid grid && TopLevel.GetTopLevel(grid)?.FocusManager?.GetFocusedElement() is null
            && IsEditing(grid))
            EndEdit(grid);
    }

    /// <summary>The edit committed, or, where it can't be (the app's validation), cancelled: Back ends it either way.</summary>
    private static void EndEdit(Avalonia.Controls.DataGrid grid)
    {
        if (!grid.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true))
            grid.CancelEdit(DataGridEditingUnit.Row);
    }

    /// <summary>Whether a cell of the grid's own (not a nested grid's) is being edited: DataGrid marks it <c>:edited</c>.</summary>
    private static bool IsEditing(Avalonia.Controls.DataGrid grid) =>
        grid.GetVisualDescendants().OfType<DataGridCell>().Any(cell =>
            cell.Classes.Contains(":edited") && ReferenceEquals(cell.FindAncestorOfType<Avalonia.Controls.DataGrid>(), grid));
}
