using Avalonia;
using Avalonia.Input;
using Avalonia.Styling;

namespace Cornflower.Tests;

/// <summary>
/// Turns Avalonia's hold off for every input element at and under a root, so a test's touch tap stays a tap.
/// </summary>
/// <remarks>
/// Avalonia's hold runs on a real 300 ms timer that any dispatcher job fires once it is due, not on
/// <see cref="TestClock"/> or the forced render ticks. A slow machine can stretch a tap past it, and the tap then becomes
/// a hold, which clicks nothing (#265, #269). A test of a tap's click puts this on its list, before or after the scene
/// is shown; a test of the hold itself (<c>ItemClickTests.A_Hold_Clicks_Nothing</c>) leaves holds on.
/// </remarks>
internal static class NoHolds
{
    public static T On<T>(T root) where T : StyledElement
    {
        root.Styles.Add(new Style(x => x.Is<InputElement>())
        {
            Setters = { new Setter(InputElement.IsHoldingEnabledProperty, false) },
        });
        return root;
    }
}
