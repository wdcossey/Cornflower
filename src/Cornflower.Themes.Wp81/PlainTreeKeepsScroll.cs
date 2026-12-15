using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Cornflower.Controls;

namespace Cornflower.Themes.Wp81;

/// <summary>
/// A press on the plain tree's row moves nothing round the tree (#313), as a press on a list's item doesn't
/// (<see cref="ListBoxOptions.KeepsScrollInListProperty"/>, #230) nor on the plain DataGrid's row (#304). A press focuses
/// the row (<c>PART_Row</c>, the item's focus target), and each ScrollViewer round it asks for the whole row as the focus
/// passes (<c>BringIntoViewOnFocusChange</c>): the tree's own takes the request, and a <see cref="Hub"/> round the tree,
/// which hears handled requests, moved to the tree's section, at once, under the finger, when the row ran past the view;
/// a page round the tree scrolled by the part of the row off its edge. Turned on by the plain tree's theme, this keeps a
/// request for one of the tree's rows raised while a press or a release is routed in the tree (a touch focuses on the
/// release): handled, so no ScrollViewer round the tree moves, and kept, so the Hub doesn't (<see cref="KeptRequests"/>).
/// The tree's own ScrollViewer has acted by then. A control inside a row (a TextBox in a header template) still brings
/// itself into view, as in Wp81's lists, and so does focus the keyboard moves: an arrow key or Tab focuses the item, not
/// its row, and Avalonia's TreeViewItem asks for its header, in every ScrollViewer round it and in the Hub.
/// </summary>
/// <remarks>
/// It marks the press, not the focus's <see cref="NavigationMethod"/>: the request is raised by the tree's own
/// ScrollViewer as the row's <c>GotFocus</c> passes it, inside the tree, before that event reaches the tree.
/// </remarks>
internal static class PlainTreeKeepsScroll
{
    /// <summary>Set by the plain tree's theme: a request for a row raised while a press or a release is routed in the tree stops at it.</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsEnabled", typeof(PlainTreeKeepsScroll));

    /// <summary>The tree a press or a release is on its way into, while it is routed and handled.</summary>
    private static Control? _pressedIn;

    static PlainTreeKeepsScroll()
    {
        IsEnabledProperty.Changed.AddClassHandler<Control>((tree, change) =>
        {
            tree.RemoveHandler(InputElement.PointerPressedEvent, OnPointer);
            tree.RemoveHandler(InputElement.PointerReleasedEvent, OnPointer);
            tree.RemoveHandler(Control.RequestBringIntoViewEvent, OnRequestBringIntoView);
            if (!change.GetNewValue<bool>())
                return;
            // On the way down, before anything in the tree focuses.
            tree.AddHandler(InputElement.PointerPressedEvent, OnPointer, RoutingStrategies.Tunnel, handledEventsToo: true);
            tree.AddHandler(InputElement.PointerReleasedEvent, OnPointer, RoutingStrategies.Tunnel, handledEventsToo: true);
            // On the tree, before the request bubbles out to the ScrollViewers and the Hub round it.
            tree.AddHandler(Control.RequestBringIntoViewEvent, OnRequestBringIntoView, RoutingStrategies.Bubble, handledEventsToo: true);
        });
    }

    public static bool GetIsEnabled(Control tree) => tree.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(Control tree, bool value) => tree.SetValue(IsEnabledProperty, value);

    private static void OnPointer(object? sender, PointerEventArgs e)
    {
        if (sender is not Control tree)
            return;

        _pressedIn = tree;
        // Cleared once the press or release has been routed and handled, its focus included, all of it synchronous.
        Dispatcher.UIThread.Post(() =>
        {
            if (ReferenceEquals(_pressedIn, tree))
                _pressedIn = null;
        }, DispatcherPriority.Send);
    }

    private static void OnRequestBringIntoView(object? sender, RequestBringIntoViewEventArgs e)
    {
        if (sender is not null && ReferenceEquals(sender, _pressedIn) && IsRowOf(e.TargetObject, sender))
            KeptRequests.Keep(e);
    }

    /// <summary>Whether <paramref name="target"/> is the row (<c>PART_Row</c>, the focus target) of one of <paramref name="tree"/>'s items.</summary>
    private static bool IsRowOf(object? target, object tree) =>
        target is Control { Name: "PART_Row", TemplatedParent: TreeViewItem item } &&
        ReferenceEquals(item.FindAncestorOfType<TreeView>(), tree);
}
