using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Cornflower.Starter.Services;

/// <summary>
/// The accents the app offers: its own first, then the phone's 20 named accents in the order its settings list them,
/// whose colours are the theme's own (<c>CornflowerAccent&lt;Name&gt;Color</c>).
/// </summary>
public static class Accents
{
    /// <summary>The app's own accent, its brand's colour, offered first and the default. Make it yours.</summary>
    public const string Own = "Cornflower";

    /// <summary>The colour of <see cref="Own"/>: cornflower blue, for the library's name.</summary>
    public static Color OwnColor => Colors.CornflowerBlue;

    public static IReadOnlyList<string> Names { get; } =
    [
        Own,
        "Lime", "Green", "Emerald", "Teal", "Cyan", "Cobalt", "Indigo", "Violet", "Pink", "Magenta",
        "Crimson", "Red", "Orange", "Amber", "Yellow", "Brown", "Olive", "Steel", "Mauve", "Taupe",
    ];

    /// <summary>The key an app redefines to change the accent everywhere.</summary>
    public const string AccentKey = "SystemColorControlAccentColor";

    /// <summary>The colour of the accent <paramref name="name"/>: the app's own, or the theme's; null for a name neither has.</summary>
    public static Color? ColorOf(IResourceHost host, string name) =>
        name == Own ? OwnColor :
        host.TryGetResource($"CornflowerAccent{name}Color", null, out var value) && value is Color color ? color : null;
}
