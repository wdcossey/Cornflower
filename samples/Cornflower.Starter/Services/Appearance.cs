using Avalonia;
using Avalonia.Styling;
using Cornflower.Controls;
using Cornflower.Starter.Models;

namespace Cornflower.Starter.Services;

/// <summary>Puts the settings that change how the app looks on the app: its theme, its accent and its motion.</summary>
public static class Appearance
{
    public static void Apply(AppSettings settings, Application app)
    {
        app.RequestedThemeVariant = settings.Theme switch
        {
            ThemeChoice.Light => ThemeVariant.Light,
            ThemeChoice.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };

        // Every accent brush of the theme is bound to this one colour, in both themes.
        if ((Accents.ColorOf(app, settings.Accent) ?? Accents.ColorOf(app, AppSettings.DefaultAccent)) is { } accent)
            app.Resources[Accents.AccentKey] = accent;

        CornflowerConfig.Animated = settings.Animations;
    }
}
