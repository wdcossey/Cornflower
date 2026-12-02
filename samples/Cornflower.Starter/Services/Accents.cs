using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Cornflower.Starter.Services;

/// <summary>
/// The phone's 20 named accents, in the order its settings list them. Their colours are the theme's own
/// (<c>CornflowerAccent&lt;Name&gt;Color</c>), so the app writes none.
/// </summary>
public static class Accents
{
    public static IReadOnlyList<string> Names { get; } =
    [
        "Lime", "Green", "Emerald", "Teal", "Cyan", "Cobalt", "Indigo", "Violet", "Pink", "Magenta",
        "Crimson", "Red", "Orange", "Amber", "Yellow", "Brown", "Olive", "Steel", "Mauve", "Taupe",
    ];

    /// <summary>The key an app redefines to change the accent everywhere.</summary>
    public const string AccentKey = "SystemColorControlAccentColor";

    /// <summary>The colour of the accent <paramref name="name"/>, from the theme; null for a name it doesn't have.</summary>
    public static Color? ColorOf(IResourceHost host, string name) =>
        host.TryGetResource($"CornflowerAccent{name}Color", null, out var value) && value is Color color ? color : null;
}
