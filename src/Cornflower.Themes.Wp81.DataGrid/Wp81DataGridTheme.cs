using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;

namespace Cornflower.Themes.Wp81.DataGrid;

/// <summary>
/// The plain DataGrid themes (ADR 0007, #243): Cornflower's design in the Windows Phone 8.1 theme's style, not a
/// reproduction, as the phone had no grid. Add it to <c>Application.Styles</c> after <c>Wp81Theme</c>, whose
/// resources and part themes it uses; the package's own Simple or Fluent styles aren't needed. It merges every file
/// under <c>Controls/</c>, found at build time, as <c>Wp81Theme</c> does.
/// </summary>
/// <example>
/// <code>
/// &lt;Application.Styles&gt;
///     &lt;SimpleTheme /&gt;
///     &lt;wp81:Wp81Theme /&gt;
///     &lt;wp81dg:Wp81DataGridTheme /&gt;
/// &lt;/Application.Styles&gt;
/// </code>
/// </example>
public class Wp81DataGridTheme : Styles
{
    private static readonly Uri BaseUri = new("avares://Cornflower.Themes.Wp81.DataGrid/");

    /// <summary>The theme, every file under Controls/ merged in ordinal order. XAML's service provider, if given, is not used.</summary>
    public Wp81DataGridTheme(IServiceProvider? _ = null)
    {
        // Glob order differs between file systems, so merge order is fixed here, as Wp81Theme fixes its own.
        foreach (var path in XamlManifest.Paths.Order(StringComparer.Ordinal))
        {
            Resources.MergedDictionaries.Add(new ResourceInclude(BaseUri) { Source = new Uri(BaseUri, path) });
        }
    }
}
