using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Cornflower.Starter.Services;
using Cornflower.Starter.Views;

namespace Cornflower.Starter;

/// <summary>
/// The app: it reads its settings and tasks, puts the settings on itself, and shows <see cref="Shell"/>, in a window
/// on desktop and as the whole screen on a phone.
/// </summary>
public partial class App : Application
{
    /// <summary>The app's name as its pages show it, in capitals.</summary>
    public const string Title = "CORNFLOWER STARTER";

    /// <summary>What the app shares; made as it starts.</summary>
    public AppServices? Services { get; private set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        Services = new AppServices(new Storage(Storage.DefaultFolder), this);
        Services.ApplySettings();

        switch (ApplicationLifetime)
        {
            case IClassicDesktopStyleApplicationLifetime desktop:
                desktop.MainWindow = new MainWindow { Content = MakeView() };
                break;
            case IActivityApplicationLifetime activity:
                // Android makes the view again when it makes the activity again.
                activity.MainViewFactory = MakeView;
                break;
            case ISingleViewApplicationLifetime singleView:
                singleView.MainView = MakeView();
                break;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private Control MakeView() => new Shell(Services!).Root;
}
