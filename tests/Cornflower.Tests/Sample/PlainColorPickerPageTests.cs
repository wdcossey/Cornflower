using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Cornflower.Sample;
using Cornflower.Sample.Pages;

namespace Cornflower.Tests.Sample;

/// <summary>
/// The sample's plain color picker page (#244): it brings the ColorPicker's theme itself, opens at its top with nothing
/// focused though its view's selected swatch is below the fold, and its line shows the colour, at load and once a
/// swatch is tapped, with the page still.
/// </summary>
public class PlainColorPickerPageTests
{
    private static void Wait(int ms = 400)
    {
        var frame = new DispatcherFrame();
        DispatcherTimer.RunOnce(() => frame.Continue = false, TimeSpan.FromMilliseconds(ms));
        Dispatcher.UIThread.PushFrame(frame);
    }

    private static ListBoxItem[] Swatches(ColorView view) =>
        view.GetVisualDescendants().OfType<ListBox>().Single(list => list.Name == "SwatchList")
            .GetVisualDescendants().OfType<ListBoxItem>().ToArray();

    [AvaloniaFact]
    public void The_Page_Opens_At_Its_Top_Though_Its_Swatch_Is_Below_The_Fold()
    {
        var page = new PlainColorPickerPage();
        using var scene = new Scene(page, height: 400);
        Wait();

        Assert.Equal("plain color picker", page.FindControl<SamplePageHeader>("Header")!.Title);
        var scroller = page.FindControl<ScrollViewer>("Scroller")!;
        var view = page.FindControl<ColorView>("View")!;
        var swatches = Swatches(view);
        Assert.Equal(20, swatches.Length);       // themed by the page's own Wp81ColorPickerTheme: the phone's accents
        Assert.True(swatches[18].IsSelected);    // mauve
        Assert.True(swatches[18].TranslatePoint(default, scroller)!.Value.Y > scroller.Viewport.Height, "the selected swatch isn't below the fold");
        Assert.Equal(default, scroller.Offset);
        Assert.Null(Assert.IsAssignableFrom<IFocusManager>(scene.Window.FocusManager).GetFocusedElement());
        Assert.Equal(view.Color, page.FindControl<ColorPicker>("Picker")!.Color);
        Assert.Equal(view.Color, page.FindControl<ColorView>("LightView")!.Color);
        Assert.Equal(Avalonia.Styling.ThemeVariant.Light, page.FindControl<ColorView>("LightView")!.ActualThemeVariant);
    }

    [AvaloniaFact]
    public void The_Line_Shows_The_Colour()
    {
        var page = new PlainColorPickerPage();
        using var scene = new Scene(page);
        Wait();

        var line = page.FindControl<TextBlock>("Picked")!;
        Assert.Equal("colour: #FF76608A", line.Text);

        var lime = Swatches(page.FindControl<ColorView>("View")!)[0];
        var at = lime.TranslatePoint(new Point(lime.Bounds.Width / 2, lime.Bounds.Height / 2), scene.Window)!.Value;
        scene.Window.MouseDown(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        scene.Window.MouseUp(at, MouseButton.Left);
        Wait();
        Assert.Equal("colour: #FFA4C400", line.Text);
        Assert.Equal(default, page.FindControl<ScrollViewer>("Scroller")!.Offset);
        Assert.Equal(page.FindControl<ColorView>("View")!.HsvColor.H, page.FindControl<ColorSlider>("Hue")!.HsvColor.H, 0.001);
    }
}
