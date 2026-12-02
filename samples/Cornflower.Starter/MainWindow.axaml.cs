using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Cornflower.Starter;

/// <summary>The desktop's window. A desktop has no Back button, so Esc is one.</summary>
public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Key != Key.Escape || e.KeyModifiers != KeyModifiers.None)
            return;

        // The same request the phone's Back button makes, so whatever takes Back there (a dialog, the check mode, the
        // page) takes Esc here.
        var back = new RoutedEventArgs(BackRequestedEvent);
        RaiseEvent(back);
        e.Handled = back.Handled;
    }
}
