namespace Cornflower.Starter.Models;

/// <summary>The app's settings, as they are saved. A new property needs a default here, for files saved without it.</summary>
public sealed class AppSettings
{
    /// <summary>The accent the app starts with: its own, Cornflower (the phone's default is Cobalt).</summary>
    public const string DefaultAccent = Services.Accents.Own;

    /// <summary>Light, dark, or the device's own.</summary>
    public ThemeChoice Theme { get; set; } = ThemeChoice.Dark;

    /// <summary>The app's own accent or one of the phone's 20 named accents (<see cref="Services.Accents.Names"/>).</summary>
    public string Accent { get; set; } = DefaultAccent;

    /// <summary>Whether Cornflower animates: off, every motion jumps to its end (<c>CornflowerConfig.Animated</c>).</summary>
    public bool Animations { get; set; } = true;

    /// <summary>Whether deleting asks first.</summary>
    public bool ConfirmDelete { get; set; } = true;
}

/// <summary>The theme the app asks for.</summary>
public enum ThemeChoice
{
    /// <summary>The device's own, light or dark.</summary>
    System,

    /// <summary>Dark, the phone's default.</summary>
    Dark,

    Light,
}
