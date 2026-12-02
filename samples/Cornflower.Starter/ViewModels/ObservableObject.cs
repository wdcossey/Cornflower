using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Cornflower.Starter.ViewModels;

/// <summary>
/// The view models' base: raises <see cref="PropertyChanged"/> when a property changes. A bigger app might take
/// CommunityToolkit.Mvvm instead; the starter needs nothing more than this.
/// </summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    /// <summary>Sets <paramref name="field"/> and raises the change; false if it already held <paramref name="value"/>.</summary>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }
}
