using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;

namespace Cornflower.Themes.Wp81.ColorPicker;

/// <summary>
/// The plain ColorPicker themes (ADR 0007, #244): Cornflower's design in the Windows Phone 8.1 theme's style, not a
/// reproduction, as the phone had no colour picker: its pattern is the phone's accent picker, a grid of swatches. Add it
/// to <c>Application.Styles</c> after <c>Wp81Theme</c>, whose resources and themes it uses; the package's own Simple or Fluent styles aren't needed. It merges every file
/// under <c>Controls/</c>, found at build time, as <c>Wp81Theme</c> does.
/// </summary>
/// <example>
/// <code>
/// &lt;Application.Styles&gt;
///     &lt;SimpleTheme /&gt;
///     &lt;wp81:Wp81Theme /&gt;
///     &lt;wp81cp:Wp81ColorPickerTheme /&gt;
/// &lt;/Application.Styles&gt;
/// </code>
/// </example>
public class Wp81ColorPickerTheme : Styles
{
    private static readonly Uri BaseUri = new("avares://Cornflower.Themes.Wp81.ColorPicker/");

    /// <summary>The theme, every file under Controls/ merged in ordinal order. XAML's service provider, if given, is not used.</summary>
    public Wp81ColorPickerTheme(IServiceProvider? _ = null)
    {
        // Glob order differs between file systems, so merge order is fixed here, as Wp81Theme fixes its own.
        foreach (var path in XamlManifest.Paths.Order(StringComparer.Ordinal))
        {
            Resources.MergedDictionaries.Add(new ResourceInclude(BaseUri) { Source = new Uri(BaseUri, path) });
        }
    }
}
