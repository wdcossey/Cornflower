using Android.App;
using Android.Content.PM;
using Avalonia.Android;

namespace Cornflower.Starter.Android;

// A fixed Java name, so it can be started with
// `am start -n io.github.wdcossey.cornflower.starter/cornflower.starter.MainActivity`.
[Activity(
    Name = "cornflower.starter.MainActivity",
    Label = "Starter",
    Theme = "@style/Starter.NoActionBar",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity;
