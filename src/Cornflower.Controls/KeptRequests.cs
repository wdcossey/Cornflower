using System.Runtime.CompilerServices;
using Avalonia.Controls;

namespace Cornflower.Controls;

/// <summary>
/// Bring-into-view requests a control keeps to itself, as a list keeps its own items' (<see cref="ListBoxOptions.StaysInList"/>):
/// marked handled, and marked here for a control round it that hears handled requests, the <see cref="Hub"/>, which
/// then moves to no section for it (#304). Handled alone isn't the mark, as a ScrollViewer in a section handles a
/// request it scrolls for, and the Hub still moves to that section. The plain DataGrid keeps the request a press's
/// focus makes (its <c>PlainGridKeepsScroll</c>), and the plain TreeView those a press or a release in it makes (its
/// <c>PlainTreeKeepsScroll</c>, #313).
/// </summary>
internal static class KeptRequests
{
    private static readonly ConditionalWeakTable<RequestBringIntoViewEventArgs, object> Kept = new();

    /// <summary>Stops <paramref name="e"/> where it is: handled, and kept from a Hub round it.</summary>
    public static void Keep(RequestBringIntoViewEventArgs e)
    {
        e.Handled = true;
        Kept.AddOrUpdate(e, e);
    }

    /// <summary>Whether a control has kept <paramref name="e"/> to itself.</summary>
    public static bool IsKept(RequestBringIntoViewEventArgs e) => Kept.TryGetValue(e, out _);
}
