using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Cornflower.Themes.Wp81.ColorPicker;

/// <summary>
/// A drag that starts on the control is the control's: it never pans the <c>ScrollViewer</c> round it. Avalonia's
/// ScrollViewer takes a touch drag past its threshold by its gesture recogniser, capturing the pointer from the
/// spectrum or the slider, so the page would scroll and the selection stop. Turned on by the plain ColorSpectrum's and
/// ColorSlider's themes, this asks Avalonia to skip gesture recognition for a press as it tunnels through the control,
/// as Wp81's Slider does (its <c>PhoneNoManipulation</c>, WinRT's <c>ManipulationMode="None"</c>, internal to
/// Cornflower.Themes.Wp81, so the same few lines are here). It changes nothing but the press's gesture flag.
/// </summary>
internal static class PlainNoPan
{
    /// <summary>Set by a theme: no pan starts on the control.</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<InputElement, bool>("IsEnabled", typeof(PlainNoPan));

    static PlainNoPan()
    {
        IsEnabledProperty.Changed.AddClassHandler<InputElement>((element, change) =>
        {
            element.RemoveHandler(InputElement.PointerPressedEvent, Prevent);
            if (change.GetNewValue<bool>())
                element.AddHandler(InputElement.PointerPressedEvent, Prevent, RoutingStrategies.Tunnel, handledEventsToo: true);
        });
    }

    public static bool GetIsEnabled(InputElement element) => element.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(InputElement element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static void Prevent(object? sender, PointerPressedEventArgs e) => e.PreventGestureRecognition();
}
