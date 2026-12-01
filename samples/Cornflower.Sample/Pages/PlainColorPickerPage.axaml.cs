using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Cornflower.Sample.Pages;

/// <summary>
/// The eleventh plain themes (#244): a ColorView on the phone's accents, its colour's swatch below the fold, with a line
/// showing the colour; a ColorPicker; a hue slider on the view's colour; and a light copy of the view.
/// </summary>
[SamplePage("plain color picker", Order = 247)]
public partial class PlainColorPickerPage : UserControl
{
    private bool _coloured;

    public PlainColorPickerPage()
    {
        InitializeComponent();

        // Mauve, the phone's own (Wp81's CornflowerAccentMauveColor, found once the page is in a window): its swatch is
        // on the last row.
        AttachedToVisualTree += (_, _) =>
        {
            if (_coloured || this.FindResource(ActualThemeVariant, "CornflowerAccentMauveColor") is not Color mauve)
                return;
            _coloured = true;
            View.Color = mauve;
            Picker.Color = mauve;
            LightView.Color = mauve;
        };

        void Update() => Picked.Text = "colour: #" + View.Color.ToUInt32().ToString("X8", System.Globalization.CultureInfo.InvariantCulture);
        Update();
        View.ColorChanged += (_, _) => Update();
    }
}
