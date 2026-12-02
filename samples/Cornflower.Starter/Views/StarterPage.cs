using Avalonia.Controls;

namespace Cornflower.Starter.Views;

/// <summary>
/// Every page of the app: a <see cref="ContentPage"/> that keeps the theme's look. Avalonia gives a subclass no theme
/// of its own, so without the override a page of the app's would draw nothing.
/// </summary>
public class StarterPage : ContentPage
{
    protected override Type StyleKeyOverride => typeof(ContentPage);
}
