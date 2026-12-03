using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Cornflower.Controls;

namespace Cornflower.Themes.Wp81.DataGrid;

/// <summary>
/// A press in the grid never moves the page (#220, #251, #252, #264). Avalonia focuses what a press lands on, and each
/// <c>ScrollViewer</c> round the focused element brings it into view as its <c>GotFocus</c> passes
/// (<c>BringIntoViewOnFocusChange</c>), so a tap on a row half off the page's edge would scroll the page by that half.
/// DataGrid has no ScrollViewer of its own (it scrolls its rows itself), so every such request goes to the page.
/// Turned on by the plain grid's theme, this stops, at the grid, the request that a pointer's focus makes, as Wp81's
/// lists stop theirs (<c>ListBoxOptions.KeepsScrollInList</c>). Focus the keyboard moves (Tab, an arrow key) or code
/// moves (an edit's TextBox) still brings its element into view, and so does any other request from inside the grid.
/// <para>
/// A press's focus is the pointer's whichever way it comes (#288): a cell's own press handler focuses the grid with
/// <c>Focus()</c>, no method, as the press is routed. Under a mouse, Avalonia has focused the cell just before, on the
/// press; under a touch or a pen it focuses only on the release, so the grid's focus came first, and the page brought the
/// whole grid into view, its top at the page's top. So the grid's own focus while a press is routed in it is the
/// pointer's too. Anything else focused in a press with no method is code's, and still brings itself into view: once
/// the grid has the focus (a first tap gives it), a tap on the current cell starts an edit, whose cell and TextBox are
/// focused in the press. (In the press that focuses the grid, what is focused after it is stopped too, as under a
/// mouse.)
/// </para>
/// </summary>
internal static class PlainGridKeepsScroll
{
    /// <summary>Set by a theme: the focus a press gives the grid or a part of it moves no ScrollViewer round the grid.</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsEnabled", typeof(PlainGridKeepsScroll));

    /// <summary>The grid whose focus a pointer has just moved, while that <c>GotFocus</c> is routed.</summary>
    private static Control? _pressFocused;

    /// <summary>The grid a press is on its way into, while it is routed and handled.</summary>
    private static Control? _pressedIn;

    static PlainGridKeepsScroll()
    {
        IsEnabledProperty.Changed.AddClassHandler<Control>((grid, change) =>
        {
            grid.RemoveHandler(InputElement.GotFocusEvent, OnGotFocus);
            grid.RemoveHandler(Control.RequestBringIntoViewEvent, OnRequestBringIntoView);
            grid.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressed);
            if (!change.GetNewValue<bool>())
                return;
            // On the grid, before the event bubbles to the ScrollViewers round it.
            grid.AddHandler(InputElement.GotFocusEvent, OnGotFocus, RoutingStrategies.Bubble, handledEventsToo: true);
            grid.AddHandler(Control.RequestBringIntoViewEvent, OnRequestBringIntoView, RoutingStrategies.Bubble, handledEventsToo: true);
            // On the way down, before the cell's own handler focuses the grid.
            grid.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        });
    }

    public static bool GetIsEnabled(Control grid) => grid.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(Control grid, bool value) => grid.SetValue(IsEnabledProperty, value);

    /// <summary>A press on its way into a grid: if it focuses the grid itself, the pointer focused it.</summary>
    private static void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control grid)
            return;

        _pressedIn = grid;
        // Cleared once the press has been routed and handled, all of it synchronous.
        Dispatcher.UIThread.Post(() =>
        {
            if (ReferenceEquals(_pressedIn, grid))
                _pressedIn = null;
        }, DispatcherPriority.Send);
    }

    private static void OnGotFocus(object? sender, FocusChangedEventArgs e)
    {
        // A press's focus: the pointer's, or the grid's own as a press is routed in it (the cell's Focus() on a touch).
        if (sender is not Control grid ||
            e.NavigationMethod != NavigationMethod.Pointer && !(ReferenceEquals(_pressedIn, grid) && ReferenceEquals(e.Source, grid)))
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
        // Kept, not only handled: a Hub round the grid hears handled requests, and would move to the grid's section.
        if (ReferenceEquals(sender, _pressFocused))
            KeptRequests.Keep(e);
    }
}
