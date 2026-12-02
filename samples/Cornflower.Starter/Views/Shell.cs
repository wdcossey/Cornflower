using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Cornflower.Controls;
using Cornflower.Starter.Models;
using Cornflower.Starter.Services;
using Cornflower.Starter.ViewModels;

namespace Cornflower.Starter.Views;

/// <summary>
/// The app's frame: a <see cref="NavigationPage"/>, the phone's Frame, which turns each page in with the turnstile,
/// inside a <see cref="PageNavigationHost"/>, which passes the phone's Back button to it. It knows the pages, and makes
/// each with its view model.
/// </summary>
public sealed class Shell : IShell
{
    private readonly AppServices _services;

    public Shell(AppServices services)
    {
        _services = services;
        Navigation = new NavigationPage();
        Root = new PageNavigationHost
        {
            Page = Navigation,
            // The host is a ContentControl, which Wp81Theme lays out at the top left as the phone's ContentControl
            // does: stretched, the page fills the screen and its app bar sits at the foot (#307).
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
        };
        Main = new MainPage { DataContext = new MainViewModel(services, this) };
        _ = Navigation.PushAsync(Main);
    }

    /// <summary>What a window or a phone's view shows.</summary>
    public PageNavigationHost Root { get; }

    public NavigationPage Navigation { get; }

    public MainPage Main { get; }

    public void ShowTask(TaskItem? task) =>
        Show(new TaskPage { DataContext = new TaskEditorViewModel(task, _services, this) });

    public void ShowSettings() =>
        Show(new SettingsPage { DataContext = new SettingsViewModel(_services, Application.Current!) });

    public void ShowAbout() => Show(new AboutPage { DataContext = new AboutViewModel() });

    public void GoBack()
    {
        if (Navigation.StackDepth > 1 && !Navigation.IsNavigating)
            _ = Navigation.PopAsync();
    }

    public async Task<bool> ConfirmAsync(string title, string message, string accept)
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            PrimaryButtonText = accept,
            SecondaryButtonText = "cancel",
        };
        var result = TopLevel.GetTopLevel(Root) is { } top ? await dialog.ShowAsync(top) : await dialog.ShowAsync();
        return result == ContentDialogResult.Primary;
    }

    private void Show(Page page)
    {
        // A NavigationPage drops a navigation asked for while one runs: a second tap mid-turn opens nothing.
        if (!Navigation.IsNavigating)
            _ = Navigation.PushAsync(page);
    }
}
