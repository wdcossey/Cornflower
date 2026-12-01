using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;

namespace Cornflower.Themes.Wp81.ColorPicker;

/// <summary>
/// The phone's accent palette as a colour palette: the 20 named accents of Wp81's <c>Tokens/Accent.axaml</c>
/// (<c>CornflowerAccent&lt;Name&gt;Color</c>), in the phone's own order (its registry's <c>Accents\0</c> to
/// <c>Accents\19</c>: lime first, taupe last), four to a row, as the phone's accent picker lays them out. The plain
/// ColorView and ColorPicker take it as their <c>Palette</c>; an app's own palette wins.
/// The colours are read from Wp81's token file itself, once, so no colour is written here (rule 5).
/// </summary>
internal sealed class PlainAccentPalette : IColorPalette
{
    /// <summary>The accents' names, in the registry's order.</summary>
    internal static readonly string[] Names =
    [
        "Lime", "Green", "Emerald", "Teal",
        "Cyan", "Cobalt", "Indigo", "Violet",
        "Pink", "Magenta", "Crimson", "Red",
        "Orange", "Amber", "Yellow", "Brown",
        "Olive", "Steel", "Mauve", "Taupe",
    ];

    private const int Columns = 4;

    private static readonly Lazy<Color[]> Swatches = new(Load);

    public int ColorCount => Columns;

    public int ShadeCount => Names.Length / Columns;

    public Color GetColor(int colorIndex, int shadeIndex) => Swatches.Value[(shadeIndex * Columns) + colorIndex];

    private static Color[] Load()
    {
        var tokens = (ResourceDictionary)AvaloniaXamlLoader.Load(new Uri("avares://Cornflower.Themes.Wp81/Tokens/Accent.axaml"));
        return Names.Select(name =>
                tokens.TryGetResource("CornflowerAccent" + name + "Color", null, out var value) && value is Color color
                    ? color
                    : throw new InvalidOperationException($"Wp81's Tokens/Accent.axaml has no CornflowerAccent{name}Color."))
            .ToArray();
    }
}
