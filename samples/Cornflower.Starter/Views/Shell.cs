using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Reactive;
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
        var main = new MainViewModel(services, this);
        Main = new MainPage { DataContext = main };
        _ = Navigation.PushAsync(Main);

        // Android makes a new view, and so a new Shell, each time it makes the activity again: the old main page stops
        // following the tasks when its view goes, so the shared task list doesn't keep it.
        Root.AttachedToVisualTree += (_, _) => main.Start();
        Root.DetachedFromVisualTree += (_, _) => main.Stop();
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

    /// <summary>
    /// Goes back from the page shown now. A NavigationPage drops a navigation asked for while one runs, so a save tapped
    /// while its page is still turning in waits for the turn to end, then goes back if that page is still shown.
    /// </summary>
    public async void GoBack()
    {
        var from = Navigation.CurrentPage;
        try
        {
            if (Navigation.IsNavigating)
                await NavigationEnds();
            if (ReferenceEquals(Navigation.CurrentPage, from) && Navigation.StackDepth > 1 && !Navigation.IsNavigating)
                await Navigation.PopAsync();
        }
        catch (OperationCanceledException)
        {
            // The turn was cancelled: the page stays, as after a Back the frame didn't take.
        }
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

    private Task NavigationEnds()
    {
        var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        IDisposable? watch = null;
        watch = Navigation.GetObservable(NavigationPage.IsNavigatingProperty).Subscribe(new AnonymousObserver<bool>(navigating =>
        {
            if (!navigating && ended.TrySetResult())
                watch?.Dispose();
        }));
        if (ended.Task.IsCompleted)
            watch.Dispose();
        return ended.Task;
    }

    private void Show(Page page)
    {
        // A NavigationPage drops a navigation asked for while one runs: a second tap mid-turn opens nothing.
        if (!Navigation.IsNavigating)
            _ = Navigation.PushAsync(page);
    }
}
