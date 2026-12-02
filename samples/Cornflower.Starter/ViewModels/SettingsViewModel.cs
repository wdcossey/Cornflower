using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Cornflower.Starter.Models;
using Cornflower.Starter.Services;

namespace Cornflower.Starter.ViewModels;

/// <summary>The settings page. Each change is put on the app at once and saved, as a phone's settings are.</summary>
public sealed class SettingsViewModel : ObservableObject
{
    private readonly AppServices _services;

    public SettingsViewModel(AppServices services, IResourceHost resources)
    {
        _services = services;
        Accents = Services.Accents.Names
            .Select(name => new AccentOption(name, Services.Accents.ColorOf(resources, name) ?? Colors.Transparent))
            .ToList();
    }

    public IReadOnlyList<ThemeOption> Themes { get; } =
    [
        new(ThemeChoice.Dark, "dark"),
        new(ThemeChoice.Light, "light"),
        new(ThemeChoice.System, "the device's"),
    ];

    public IReadOnlyList<AccentOption> Accents { get; }

    public ThemeOption SelectedTheme
    {
        get => Themes.FirstOrDefault(t => t.Choice == _services.Settings.Theme) ?? Themes[0];
        set
        {
            // A ComboBox's selection is null for a moment while its items change: nothing to save then.
            if (value is not null)
                Change(s => s.Theme = value.Choice);
        }
    }

    public AccentOption SelectedAccent
    {
        get => Accents.FirstOrDefault(a => a.Name == _services.Settings.Accent)
               ?? Accents.First(a => a.Name == AppSettings.DefaultAccent);
        set
        {
            if (value is not null)
                Change(s => s.Accent = value.Name);
        }
    }

    public bool Animations
    {
        get => _services.Settings.Animations;
        set => Change(s => s.Animations = value);
    }

    public bool ConfirmDelete
    {
        get => _services.Settings.ConfirmDelete;
        set => Change(s => s.ConfirmDelete = value);
    }

    /// <summary>Every setting back to its default.</summary>
    public void Reset()
    {
        _services.ResetSettings();
        OnPropertyChanged(string.Empty);
    }

    private void Change(Action<AppSettings> change, [CallerMemberName] string? name = null)
    {
        _services.ChangeSettings(change);
        OnPropertyChanged(name);
    }
}

/// <summary>A theme the settings offer.</summary>
public sealed record ThemeOption(ThemeChoice Choice, string Name);

/// <summary>An accent the settings offer: its name, and a swatch of it.</summary>
public sealed record AccentOption(string Name, Color Color)
{
    /// <summary>The name as the phone shows it, in lower case.</summary>
    public string DisplayName => Name.ToLowerInvariant();

    public IBrush Swatch { get; } = new ImmutableSolidColorBrush(Color);
}
