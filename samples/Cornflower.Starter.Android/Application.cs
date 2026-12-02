using Android.Runtime;
using Avalonia.Android;

namespace Cornflower.Starter.Android;

// No font is added here: the text is Selawik, which Wp81Theme bundles.
[global::Android.App.Application]
public class Application : AvaloniaAndroidApplication<App>
{
    protected Application(nint javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }
}
