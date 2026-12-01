using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Cornflower.Themes.Wp81.DataGrid;

/// <summary>
/// A press in the grid never moves the page (#220, #251, #252, #264). Avalonia focuses what a press lands on, and each
/// <c>ScrollViewer</c> round the focused element brings it into view as its <c>GotFocus</c> passes
/// (<c>BringIntoViewOnFocusChange</c>), so a tap on a row half off the page's edge would scroll the page by that half.
/// DataGrid has no ScrollViewer of its own (it scrolls its rows itself), so every such request goes to the page.
/// Turned on by the plain grid's theme, this stops, at the grid, the request that a pointer's focus makes, as Wp81's
/// lists stop theirs (<c>ListBoxOptions.KeepsScrollInList</c>). Focus the keyboard moves (Tab, an arrow key) or code
/// moves (an edit's TextBox) still brings its element into view, and so does any other request from inside the grid.
/// </summary>
internal static class PlainGridKeepsScroll
{
    /// <summary>Set by a theme: the focus a press gives the grid or a part of it moves no ScrollViewer round the grid.</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsEnabled", typeof(PlainGridKeepsScroll));

    /// <summary>The grid whose focus a pointer has just moved, while that <c>GotFocus</c> is routed.</summary>
    private static Control? _pressFocused;

    static PlainGridKeepsScroll()
    {
        IsEnabledProperty.Changed.AddClassHandler<Control>((grid, change) =>
        {
            grid.RemoveHandler(InputElement.GotFocusEvent, OnGotFocus);
            grid.RemoveHandler(Control.RequestBringIntoViewEvent, OnRequestBringIntoView);
            if (!change.GetNewValue<bool>())
                return;
            // On the grid, before the event bubbles to the ScrollViewers round it.
            grid.AddHandler(InputElement.GotFocusEvent, OnGotFocus, RoutingStrategies.Bubble, handledEventsToo: true);
            grid.AddHandler(Control.RequestBringIntoViewEvent, OnRequestBringIntoView, RoutingStrategies.Bubble, handledEventsToo: true);
        });
    }

    public static bool GetIsEnabled(Control grid) => grid.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(Control grid, bool value) => grid.SetValue(IsEnabledProperty, value);

    private static void OnGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (sender is not Control grid || e.NavigationMethod != NavigationMethod.Pointer)
            return;

        _pressFocused = grid;
        // Cleared once this GotFocus has been routed and handled, all of it synchronous.
        Dispatcher.UIThread.Post(() =>
        {
            if (ReferenceEquals(_pressFocused, grid))
                _pressFocused = null;
        }, DispatcherPriority.Send);
    }

    private static void OnRequestBringIntoView(object? sender, RequestBringIntoViewEventArgs e)
    {
        if (ReferenceEquals(sender, _pressFocused))
            e.Handled = true;
    }
}
