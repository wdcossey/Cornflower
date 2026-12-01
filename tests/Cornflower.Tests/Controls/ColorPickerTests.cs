using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Simple;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Cornflower.Controls;
using Cornflower.Themes.Wp81;
using Cornflower.Themes.Wp81.ColorPicker;
using static Cornflower.Tests.Controls.PlainParts;

namespace Cornflower.Tests.Controls;

/// <summary>
/// The plain ColorView, ColorPicker, ColorSpectrum, ColorSlider and ColorPreviewer (ADR 0007, #244), in
/// Cornflower.Themes.Wp81.ColorPicker, on the pattern of the phone's accent picker: a grid of the phone's 20 accents,
/// four to a row, which the view opens on; the swatch selected edged in the accent; square surfaces edged by the 1.5
/// line; sliders that read as Wp81's Slider; the tab headers in batch 5's look; Wp81's radio buttons and TextBox; a
/// selection that never moves the page, and drags that never scroll it. With no theme for them the package's controls
/// have no template, so these fail without the themes.
/// </summary>
public class ColorPickerTests
{
    private static ThemeVariant Variant(string variant) => variant == "dark" ? ThemeVariant.Dark : ThemeVariant.Light;

    private static IStyle[] Themes => [new SimpleTheme(), new Wp81Theme(), new Wp81ColorPickerTheme()];

    private static Scene Show(Control content, ThemeVariant? variant = null) => new(content, variant, themes: Themes);

    private static void Near(double expected, double actual) =>
        Assert.InRange(actual, expected - 1 / Scene.ReferenceScaling, expected + 1 / Scene.ReferenceScaling);

    private static ListBox Swatches(ColorView view) => Part<ListBox>(view, "SwatchList");

    private static ListBoxItem[] SwatchItems(ColorView view) =>
        Swatches(view).GetVisualDescendants().OfType<ListBoxItem>().ToArray();

    private static Color Accent(StyledElement element, string name) => Resource<Color>(element, "CornflowerAccent" + name + "Color");

    private static void Settle()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    // The spectrum makes its colours off the UI thread; a press before they are made picks nothing.
    private static void WaitForColours(ColorSpectrum spectrum)
    {
        var rectangle = Part<Rectangle>(spectrum, "PART_SpectrumRectangle");
        for (var i = 0; i < 500 && rectangle.Fill is null; i++)
        {
            Thread.Sleep(10);
            Settle();
        }
        Assert.NotNull(rectangle.Fill);
    }

    private static void Drag(Scene scene, Point start, Point by)
    {
        var touch = scene.Window.TouchBegin(start);
        for (var step = 1; step <= 10; step++)
        {
            scene.Window.TouchMove(touch, start + by * (step / 10.0));
            Dispatcher.UIThread.RunJobs();
        }
        scene.Window.TouchEnd(touch, start + by);
        Dispatcher.UIThread.RunJobs();
    }

    // The pattern: the phone's accent picker. The view opens on its swatches, the phone's 20 accents in the phone's
    // order, four to a row, each a square as wide as its column; the tabs are in Avalonia's order, headed by words.
    [AvaloniaTheory]
    [InlineData("dark")]
    [InlineData("light")]
    public void A_ColorView_Opens_On_The_Phones_Accents_Four_To_A_Row(string variant)
    {
        var view = new ColorView { Width = 400 };
        using var scene = Show(view, Variant(variant));

        Assert.Equal(1, view.SelectedIndex);
        Assert.Equal(4, view.PaletteColumnCount);
        string[] order = ["Lime", "Green", "Emerald", "Teal", "Cyan", "Cobalt", "Indigo", "Violet", "Pink", "Magenta",
            "Crimson", "Red", "Orange", "Amber", "Yellow", "Brown", "Olive", "Steel", "Mauve", "Taupe"];
        Assert.Equal(order.Select(name => Accent(view, name)), view.PaletteColors!);

        var items = SwatchItems(view);
        Assert.Equal(20, items.Length);
        var side = items[0].Bounds.Width;
        Near(Swatches(view).Bounds.Width / 4, side);
        Assert.All(items, item => { Near(side, item.Bounds.Width); Near(side, item.Bounds.Height); });
        Near(side, items[4].Bounds.Y - items[0].Bounds.Y);       // the fifth starts the second row
        Near(0, items[3].Bounds.Y - items[0].Bounds.Y);          // the fourth ends the first

        var tabs = Part<TabControl>(view, "PART_TabControl").Items.Cast<TabItem>().ToArray();
        Assert.Equal(["spectrum", "palette", "components"], tabs.Select(tab => (string)tab.Header!));
        Assert.All(tabs, tab => Assert.Same(Resource<ControlTheme>(view, "Wp81PlainColorTabItemTheme"), tab.Theme));
    }

    // A swatch: its colour inside a 2.5 gap and a 2.5 edge, the edge transparent at rest and the accent when selected;
    // a tap selects it and makes it the view's colour; the press tilts it.
    [AvaloniaTheory]
    [InlineData("dark")]
    [InlineData("light")]
    public void A_Tapped_Swatch_Is_The_Colour_Edged_In_The_Accent(string variant)
    {
        var view = new ColorView { Width = 400 };
        using var scene = Show(view, Variant(variant));
        var items = SwatchItems(view);
        var teal = items[3];

        var edge = Part<Border>(teal, "SwatchBorder");
        Assert.Equal(new Thickness(2.5), edge.BorderThickness);
        Assert.Equal(new Thickness(2.5), edge.Padding);
        Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(edge.BorderBrush).Color);
        var colour = Part<ContentPresenter>(teal, "PART_ContentPresenter");
        Near(teal.Bounds.Width - 10, colour.Bounds.Width);

        var at = Press(scene, teal);
        Assert.NotEqual(TiltState.Rest, Tilt.Current(teal));
        Assert.Equal(TiltState.Rest, Tilt.Current(items[2]));
        Release(scene, at);

        Assert.True(teal.IsSelected);
        Assert.Equal(Accent(view, "Teal"), view.Color);
        Assert.Same(Resource<IBrush>(view, "PhoneAccentBrush"), edge.BorderBrush);
        Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(Part<Border>(items[2], "SwatchBorder").BorderBrush).Color);

        // A colour set from code selects its swatch.
        view.Color = Accent(view, "Taupe");
        Dispatcher.UIThread.RunJobs();
        Assert.True(items[19].IsSelected);
    }

    // The phone's lists never move the page for a selection (#220, #251, #252, #264): a view low on a page with its
    // colour's swatch on the last row doesn't scroll the page to it at load, nor from code, nor when a half-hidden
    // swatch is tapped.
    [AvaloniaFact]
    public void A_Selection_Doesnt_Scroll_The_Page()
    {
        var view = new ColorView { Width = 400 };
        var page = new ScrollViewer { Height = 300, Content = new StackPanel { Children = { new Border { Height = 600 }, view } } };
        using var scene = Show(new StackPanel { Children = { page } });
        view.Color = Accent(view, "Mauve");
        Settle();

        Assert.True(SwatchItems(view)[18].IsSelected);
        Assert.Equal(0, page.Offset.Y);

        view.Color = Accent(view, "Lime");
        Settle();
        Assert.Equal(0, page.Offset.Y);

        // Scroll so the first row is half off the page's top, then tap the bottom of a swatch on it.
        var first = SwatchItems(view)[1];
        var top = first.TranslatePoint(default, page.Content as Visual ?? page)!.Value.Y;
        page.Offset = new Vector(0, top + first.Bounds.Height / 2);
        Settle();
        var offset = page.Offset.Y;
        var at = first.TranslatePoint(new Point(first.Bounds.Width / 2, first.Bounds.Height - 8), scene.Window)!.Value;
        scene.Window.MouseDown(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Release(scene, at);
        Settle();
        Assert.True(first.IsSelected);
        Assert.Equal(offset, page.Offset.Y);
    }

    // The spectrum: a square as wide as it is given in a page that scrolls (Simple's would be 0 tall there), edged by the
    // 1.5 line in PhoneLowBrush with no rounded corners; its ring white over a dark colour and black over a light one.
    [AvaloniaTheory]
    [InlineData("dark")]
    [InlineData("light")]
    public void The_Spectrum_Is_A_Square_Edged_By_The_Line(string variant)
    {
        var spectrum = new ColorSpectrum { CornerRadius = new CornerRadius(12), Color = Colors.Blue };
        var page = new ScrollViewer { Content = new StackPanel { Width = 300, Children = { spectrum } } };
        using var scene = Show(page, Variant(variant));
        Settle();

        Near(300, spectrum.Bounds.Width);
        Near(300, spectrum.Bounds.Height);
        Near(300, Part<Panel>(spectrum, "PART_SizingPanel").Bounds.Height);
        var edge = Part<Rectangle>(spectrum, "BorderRectangle");
        Assert.True(edge.IsVisible);
        Assert.Equal(1.5, edge.StrokeThickness);
        Assert.Same(Resource<IBrush>(spectrum, "PhoneLowBrush"), edge.Stroke);
        Assert.Equal(0, edge.RadiusX);
        Assert.Equal(0, Part<Rectangle>(spectrum, "PART_SpectrumRectangle").RadiusX);

        var ring = Part<Ellipse>(spectrum, "SelectionEllipse");
        Assert.Equal(2.5, ring.StrokeThickness);
        Assert.Equal(16, Part<Panel>(spectrum, "PART_SelectionEllipsePanel").Width);
        Assert.Contains(":light-selector", spectrum.Classes);
        Assert.Same(Resource<IBrush>(spectrum, "FocusVisualWhiteStrokeThemeBrush"), ring.Stroke);
        // Over white (the spectrum shows its colours at full value), black.
        var light = new ColorSpectrum { Width = 100, Height = 100, Color = Colors.White };
        ((StackPanel)page.Content!).Children.Add(light);
        Settle();
        Assert.Contains(":dark-selector", light.Classes);
        Assert.Same(Resource<IBrush>(light, "FocusVisualBlackStrokeThemeBrush"), Part<Ellipse>(light, "SelectionEllipse").Stroke);

        spectrum.Shape = ColorSpectrumShape.Ring;
        Settle();
        Assert.False(edge.IsVisible);
        var round = Part<Ellipse>(spectrum, "BorderEllipse");
        Assert.True(round.IsVisible);
        Assert.Equal(1.5, round.StrokeThickness);
    }

    // A drag on the spectrum or a slider moves the colour and never scrolls the page round it (PlainNoPan, as Wp81's
    // Slider's PhoneNoManipulation); a drag beside them still scrolls it.
    [AvaloniaFact]
    public void A_Drag_On_The_Spectrum_Or_A_Slider_Never_Scrolls_The_Page()
    {
        var spectrum = new ColorSpectrum { Color = Colors.Red };
        var slider = new ColorSlider { ColorComponent = ColorComponent.Component1, ColorModel = ColorModel.Hsva, HsvColor = Colors.Red.ToHsv() };
        var filler = new Border { Height = 2000, Background = Brushes.Transparent };
        var page = new ScrollViewer { Content = new StackPanel { Width = 300, Children = { spectrum, slider, filler } } };
        using var scene = Show(page);
        Settle();

        WaitForColours(spectrum);
        var hue = spectrum.HsvColor;
        Drag(scene, spectrum.TranslatePoint(new Point(150, 250), scene.Window)!.Value, new Point(-40, -150));
        Assert.Equal(0, page.Offset.Y);
        Assert.NotEqual(hue, spectrum.HsvColor);

        var value = slider.Value;
        Drag(scene, slider.TranslatePoint(new Point(100, 28), scene.Window)!.Value, new Point(100, -150));
        Assert.Equal(0, page.Offset.Y);
        Assert.NotEqual(value, slider.Value);

        Drag(scene, filler.TranslatePoint(new Point(150, 100), scene.Window)!.Value, new Point(0, -150));
        Assert.True(page.Offset.Y > 0, "a drag beside them didn't scroll the page");
    }

    // A colour slider reads as Wp81's Slider: PhoneButtonMinHeight across, the colour's range on a track the phone's 9
    // thick in the middle, edged by the line, the phone's 9.5 × 19 thumb, black or white by the colour under it, dimmed
    // when disabled; vertical, the same turned.
    [AvaloniaTheory]
    [InlineData("dark")]
    [InlineData("light")]
    public void A_ColorSlider_Reads_As_Wp81s_Slider(string variant)
    {
        var slider = new ColorSlider { Width = 300, IsPerceptive = false, ColorComponent = ColorComponent.Component3, ColorModel = ColorModel.Rgba, Color = Colors.Black };
        var vertical = new ColorSlider { Height = 300, Orientation = Orientation.Vertical, ColorComponent = ColorComponent.Alpha, HsvColor = Colors.Red.ToHsv(), HorizontalAlignment = HorizontalAlignment.Left };
        using var scene = Show(new StackPanel { Children = { slider, vertical } }, Variant(variant));
        Settle();

        Near(57.5, slider.Bounds.Height);
        var track = Part<Panel>(slider, "TrackRect");
        Near(9, track.Bounds.Height);
        Near((57.5 - 9) / 2, track.Bounds.Y);
        Assert.True(track.ClipToBounds);
        Near(57.5, Part<Track>(slider, "PART_Track").Bounds.Height);
        // The colour's range: ColorSlider's ImageBrush, of the Track's size, which it fills, so the brush isn't squeezed.
        var fill = Part<Rectangle>(slider, "TrackFill");
        Assert.IsType<ImageBrush>(slider.Background);
        Assert.Same(slider.Background, fill.Fill);
        Near(Part<Track>(slider, "PART_Track").Bounds.Height, fill.Bounds.Height);
        Near(Part<Track>(slider, "PART_Track").Bounds.Width, fill.Bounds.Width);
        var edge = Part<Border>(slider, "TrackEdge");
        Assert.Equal(new Thickness(1.5), edge.BorderThickness);
        Assert.Same(Resource<IBrush>(slider, "PhoneLowBrush"), edge.BorderBrush);

        var thumb = Part<Thumb>(slider, "ColorSliderThumb");
        var drawn = thumb.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "ThumbBorder");
        Near(9.5, drawn.Bounds.Width);
        Near(19, drawn.Bounds.Height);
        // A dark colour under the thumb: white, edged in black.
        Assert.Contains(":light-selector", slider.Classes);
        Assert.Same(Resource<IBrush>(slider, "FocusVisualWhiteStrokeThemeBrush"), thumb.Background);
        Assert.Same(Resource<IBrush>(slider, "FocusVisualBlackStrokeThemeBrush"), thumb.BorderBrush);
        slider.Color = Colors.White;
        Settle();
        Assert.Contains(":dark-selector", slider.Classes);
        Assert.Same(Resource<IBrush>(slider, "FocusVisualBlackStrokeThemeBrush"), thumb.Background);
        Assert.Same(Resource<IBrush>(slider, "FocusVisualWhiteStrokeThemeBrush"), thumb.BorderBrush);
        // Neither, over a colour mostly transparent: the phone's Slider thumb, edged in the page's colour.
        slider.ColorComponent = ColorComponent.Alpha;
        slider.Color = Color.FromArgb(40, 255, 255, 255);
        Settle();
        Assert.DoesNotContain(":dark-selector", slider.Classes);
        Assert.DoesNotContain(":light-selector", slider.Classes);
        Assert.Same(Resource<IBrush>(slider, "SliderThumbBackgroundThemeBrush"), thumb.Background);
        Assert.Same(Resource<IBrush>(slider, "ApplicationPageBackgroundThemeBrush"), thumb.BorderBrush);

        Near(57.5, vertical.Bounds.Width);
        Near(9, Part<Panel>(vertical, "TrackRect").Bounds.Width);
        Near(Part<Track>(vertical, "PART_Track").Bounds.Width, Part<Rectangle>(vertical, "TrackFill").Bounds.Width);
        var turned = Part<Thumb>(vertical, "ColorSliderThumb").GetVisualDescendants().OfType<Border>().Single(border => border.Name == "ThumbBorder");
        Near(19, turned.Bounds.Width);
        Near(9.5, turned.Bounds.Height);

        Assert.Equal(1, Part<Panel>(slider, "Ink").Opacity);
        slider.IsEnabled = false;
        Settle();
        Assert.Equal(0.4, Part<Panel>(slider, "Ink").Opacity);
    }

    // Disabled, the track and thumb are at 0.4 as one layer: the track doesn't show through the thumb. A white colour on
    // its red slider: the thumb, black (:dark-selector), over the track's white at its value; at 0.4 as one layer, over
    // the dark page, the thumb's middle is black. Drawn apart, the white track would show through it.
    [AvaloniaFact]
    public void Disabled_The_Slider_Is_Faded_As_One_Layer()
    {
        var slider = new ColorSlider { Width = 300, IsPerceptive = false, ColorComponent = ColorComponent.Component1, ColorModel = ColorModel.Rgba, Color = Colors.White, IsEnabled = false };
        using var scene = Show(new StackPanel { Children = { slider } });
        Settle();

        var thumb = Part<Thumb>(slider, "ColorSliderThumb");
        Assert.Contains(":dark-selector", slider.Classes);
        var middle = thumb.TranslatePoint(new Point(thumb.Bounds.Width / 2, thumb.Bounds.Height / 2), scene.Window)!.Value * Scene.ReferenceScaling;
        using var frame = scene.Capture();
        var pixel = Frames.PixelAt(frame, (int)middle.X, (int)middle.Y);
        Assert.True(pixel.R < 10 && pixel.G < 10 && pixel.B < 10, $"the track shows through the disabled thumb: {pixel}");
    }

    // The previewer: PhoneButtonMinHeight tall, edged by the line, no corners or shadow; two darker and two lighter
    // square cells round the colour, which a tap makes the colour; without them, the colour alone.
    [AvaloniaTheory]
    [InlineData("dark")]
    [InlineData("light")]
    public void The_Previewer_Is_A_Strip_With_Square_Accent_Cells(string variant)
    {
        var previewer = new ColorPreviewer { Width = 400, CornerRadius = new CornerRadius(12), HsvColor = new HsvColor(1, 200, 0.5, 0.5) };
        using var scene = Show(new StackPanel { Children = { previewer } }, Variant(variant));
        Settle();

        Near(57.5, previewer.Bounds.Height);
        var edge = Part<Border>(previewer, "PART_Edge");
        Assert.Equal(new Thickness(1.5), edge.BorderThickness);
        Assert.Same(Resource<IBrush>(previewer, "PhoneLowBrush"), edge.BorderBrush);
        Assert.Equal(default, edge.CornerRadius);
        Assert.DoesNotContain(previewer.GetVisualDescendants().OfType<Border>(), border => border.BoxShadow.Count > 0);

        string[] cells = ["PART_AccentDecrement2Border", "PART_AccentDecrement1Border", "PART_AccentIncrement1Border", "PART_AccentIncrement2Border"];
        var preview = Part<Border>(previewer, "PreviewBorder");
        var inside = preview.Bounds.Height;
        Near(57.5 - 3, inside);
        foreach (var name in cells)
        {
            var cell = Part<Border>(previewer, name);
            Near(inside, cell.Bounds.Width);
            Near(inside, cell.Bounds.Height);
        }
        // In order: the two darker, the colour, the two lighter.
        var xs = cells.Take(2).Append("PreviewBorder").Concat(cells.Skip(2))
            .Select(name => Part<Border>(previewer, name).TranslatePoint(default, previewer)!.Value.X).ToArray();
        Assert.Equal(xs.Order(), xs);
        Near(Part<Border>(previewer, "PART_AccentIncrement1Border").TranslatePoint(default, previewer)!.Value.X - xs[2], preview.Bounds.Width);

        var lighter = ((ISolidColorBrush)Part<Border>(previewer, "PART_AccentIncrement2Border").Background!).Color;
        var at = Press(scene, Part<Border>(previewer, "PART_AccentIncrement2Border"));
        Release(scene, at);
        Assert.Equal(lighter, previewer.HsvColor.ToRgb());

        previewer.IsAccentColorsVisible = false;
        Settle();
        Assert.All(cells, name => Assert.False(Part<Border>(previewer, name).GetVisualAncestors().OfType<PlainSquare>().First().IsVisible));
        Near(previewer.Bounds.Width - 3, preview.Bounds.Width);
    }

    // Narrower than its cells, each cell stays a square, the last ones smaller.
    [AvaloniaFact]
    public void In_A_Narrow_Previewer_The_Cells_Stay_Square()
    {
        var previewer = new ColorPreviewer { Width = 140, HsvColor = new HsvColor(1, 200, 0.5, 0.5) };
        using var scene = Show(new StackPanel { Children = { previewer } });
        Settle();

        foreach (var name in new[] { "PART_AccentDecrement2Border", "PART_AccentDecrement1Border", "PART_AccentIncrement1Border", "PART_AccentIncrement2Border" })
        {
            var cell = Part<Border>(previewer, name);
            Near(cell.Bounds.Width, cell.Bounds.Height);
        }
        Assert.True(Part<Border>(previewer, "PART_AccentIncrement2Border").Bounds.Width < 50, "the narrow previewer's last cell isn't smaller");
    }

    // A component's letter goes with its row: hidden when the row shows neither a box nor a slider.
    [AvaloniaFact]
    public void A_Components_Letter_Hides_With_Its_Row()
    {
        var view = new ColorView { Width = 400, SelectedIndex = 2 };
        using var scene = Show(view);
        Settle();
        TextBlock[] Letters() => view.GetVisualDescendants().OfType<TextBlock>()
            .Where(text => text.TemplatedParent == view && text.Text is "R" or "G" or "B" or "A" && text.IsEffectivelyVisible).ToArray();

        Assert.Equal(4, Letters().Length);
        view.IsComponentTextInputVisible = false;
        Settle();
        Assert.Equal(4, Letters().Length);
        view.IsComponentSliderVisible = false;
        Settle();
        Assert.Empty(Letters());
    }

    // The components: RGB and HSV as Wp81's radio buttons, the hex value in Wp81's TextBox headed "hex" with no button in
    // it (#254), each component's letter, its whole number in the plain NumericUpDown with no spinner, and its slider.
    [AvaloniaTheory]
    [InlineData("dark")]
    [InlineData("light")]
    public void The_Components_Are_Wp81s_Radio_Buttons_TextBox_And_Sliders(string variant)
    {
        var view = new ColorView { Width = 400, SelectedIndex = 2 };
        using var scene = Show(view, Variant(variant));
        view.Color = Accent(view, "Cobalt");
        Settle();

        var rgb = Part<RadioButton>(view, "RgbRadioButton");
        var hsv = Part<RadioButton>(view, "HsvRadioButton");
        Assert.Same(Resource<ControlTheme>(view, "Wp81PlainColorModelRadioButtonTheme"), rgb.Theme);
        var circle = Part<Ellipse>(rgb, "CheckBackground");
        Near(25.5, circle.Bounds.Width);
        Assert.Equal(2.5, circle.StrokeThickness);
        Assert.Same(Resource<IBrush>(view, "PhoneRadioCheckBoxBorderBrush"), circle.Stroke);
        Assert.True(rgb.IsChecked);
        Assert.True(Part<Ellipse>(rgb, "CheckMark").IsVisible);
        Assert.False(Part<Ellipse>(hsv, "CheckMark").IsVisible);
        Assert.True(hsv.Bounds.X > rgb.Bounds.Right - 1, "the two radio buttons aren't side by side");

        var at = Press(scene, hsv);
        Assert.Same(Resource<IBrush>(view, "ButtonPressedBackgroundThemeBrush"), Part<Ellipse>(hsv, "CheckBackground").Fill);
        Assert.NotEqual(TiltState.Rest, Tilt.Current(hsv));
        Release(scene, at);
        Assert.Equal(ColorModel.Hsva, view.ColorModel);
        Assert.True(Part<Ellipse>(hsv, "CheckMark").IsVisible);

        var hex = Part<TextBox>(view, "PART_HexTextBox");
        Assert.Equal("hex", ControlHeader.GetHeader(hex));
        Assert.Contains(hex.GetVisualDescendants().OfType<Border>(), border => border.Name == "BorderElement");   // Wp81's TextBox
        Assert.Empty(hex.GetVisualDescendants().OfType<Button>());
        Assert.Equal("3E65FFFF", hex.Text);

        var red = Part<NumericUpDown>(view, "Component1NumericUpDown");
        Assert.False(red.ShowButtonSpinner);
        Assert.Equal(109, red.Width);
        Assert.Equal("H", view.GetVisualDescendants().OfType<TextBlock>().Single(text => text.TemplatedParent == view && text.Parent is Panel { } row && Grid.GetRow(row) == 2 && text.IsVisible).Text);
        var slider = Part<ColorSlider>(view, "Component1Slider");
        Assert.Equal(slider.Value, (double)red.Value!, 0.001);
        Assert.Equal(Math.Round(slider.Value).ToString(System.Globalization.CultureInfo.CurrentCulture), Part<TextBox>(red, "PART_TextBox").Text);
    }

    // A tab's header: batch 5's look by its keys: the Pivot header's size, unselected dimmed and selected in the
    // foreground, the tilt on a press.
    [AvaloniaTheory]
    [InlineData("dark")]
    [InlineData("light")]
    public void A_Tabs_Header_Is_The_Pivot_Headers_Look(string variant)
    {
        var view = new ColorView { Width = 400 };
        using var scene = Show(view, Variant(variant));
        var tabs = Part<TabControl>(view, "PART_TabControl").Items.Cast<TabItem>().ToArray();

        Assert.Equal(Resource<double>(view, "PivotHeaderItemFontSize"), tabs[0].FontSize);
        Assert.Equal(Resource<Thickness>(view, "CornflowerPlainTabHeaderMargin"), tabs[0].Margin);
        Assert.Same(Resource<IBrush>(view, "PivotHeaderForegroundUnselectedBrush"), Part<ContentPresenter>(tabs[0], "PART_ContentPresenter").Foreground);
        Assert.Same(Resource<IBrush>(view, "PivotHeaderForegroundSelectedBrush"), Part<ContentPresenter>(tabs[1], "PART_ContentPresenter").Foreground);

        var at = Press(scene, tabs[0]);
        Assert.NotEqual(TiltState.Rest, Tilt.Current(tabs[0]));
        Release(scene, at);
        Assert.Equal(0, view.SelectedIndex);
        Assert.True(Part<ColorSpectrum>(view, "ColorSpectrum").IsEffectivelyVisible);
    }

    // The spectrum's tab: the spectrum a square between the two vertical sliders, each PhoneButtonMinHeight wide; and
    // the previewer under the tabs, inset as the content is.
    [AvaloniaFact]
    public void The_Spectrum_Tab_Holds_The_Spectrum_Between_Two_Sliders()
    {
        var view = new ColorView { Width = 400, SelectedIndex = 0, Color = Colors.Orange };
        using var scene = Show(new ScrollViewer { Content = view });
        Settle();

        var spectrum = Part<ColorSpectrum>(view, "ColorSpectrum");
        var third = Part<ColorSlider>(view, "ColorSpectrumThirdComponentSlider");
        var alpha = Part<ColorSlider>(view, "ColorSpectrumAlphaSlider");
        Near(57.5, third.Bounds.Width);
        Near(57.5, alpha.Bounds.Width);
        Near(400 - 38 - 115, spectrum.Bounds.Width);
        Near(spectrum.Bounds.Width, spectrum.Bounds.Height);
        Near(spectrum.Bounds.Height, third.Bounds.Height);

        var previewer = Part<ColorPreviewer>(view, "Previewer");
        Near(400 - 38, previewer.Bounds.Width);
        Assert.Equal(Colors.Orange, previewer.HsvColor.ToRgb());
    }

    // An app's own palette wins over the phone's accents.
    [AvaloniaFact]
    public void An_Apps_Own_Palette_Wins()
    {
        var view = new ColorView { Width = 400, Palette = new FlatHalfColorPalette() };
        using var scene = Show(view);

        Assert.Equal(new FlatHalfColorPalette().ColorCount, view.PaletteColumnCount);
        Assert.Equal(new FlatHalfColorPalette().GetColor(0, 0), view.PaletteColors!.First());
    }

    // The picker: Wp81's plain DropDownButton showing the colour as a swatch edged by the line; its flyout holds a
    // ColorView in the plain theme, on the phone's accents, bound to the picker, so a swatch picked there is the
    // picker's colour.
    [AvaloniaTheory]
    [InlineData("dark")]
    [InlineData("light")]
    public void A_ColorPicker_Is_A_DropDownButton_Whose_Flyout_Picks_A_Swatch(string variant)
    {
        var picker = new ColorPicker { Color = Colors.Orange, IsAlphaVisible = false };
        using var scene = Show(new StackPanel { Children = { picker } }, Variant(variant));
        Settle();
        Assert.True(picker.Bounds.Width < 200, "the picker isn't as wide as its button");

        var button = Part<DropDownButton>(picker, "PART_DropDownButton");
        Assert.Contains(button.GetVisualDescendants().OfType<LucideIcon>(), icon => icon.Name == "Chevron");    // Wp81's plain DropDownButton
        var swatch = button.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "Swatch");
        Assert.Equal(Colors.Orange, Assert.IsAssignableFrom<ISolidColorBrush>(swatch.Background).Color);
        Assert.Equal(new Thickness(1.5), swatch.BorderThickness);
        Assert.True(swatch.Bounds.Width > 19, "the swatch doesn't fill the button's width");
        Assert.True(swatch.Bounds.Height > 19, "the swatch doesn't fill the button's height");
        Near(Part<ContentPresenter>(button, "PART_ContentPresenter").Bounds.Width, swatch.Bounds.Width);

        var flyout = Assert.IsType<Flyout>(button.Flyout);
        flyout.ShowAt(button);
        Settle();
        var view = Assert.IsType<ColorView>(flyout.Content);
        Assert.Same(picker, view.TemplatedParent);
        Assert.NotNull(view.GetVisualAncestors().OfType<FlyoutPresenter>().FirstOrDefault());
        Assert.Equal(1, view.SelectedIndex);
        Assert.Equal(Colors.Orange, view.Color);
        Assert.Equal(AlphaComponentPosition.Trailing, view.HexInputAlphaPosition);
        Assert.False(view.IsAlphaVisible);                       // the picker's own settings reach the view
        view.SelectedIndex = 2;
        view.ColorModel = ColorModel.Hsva;
        Settle();
        Assert.Equal(2, picker.SelectedIndex);                   // and the view's tab and model the picker
        Assert.Equal(ColorModel.Hsva, picker.ColorModel);
        picker.SelectedIndex = 1;
        Settle();

        var items = SwatchItems(view);
        Assert.Equal(20, items.Length);
        var at = Press(scene, items[5]);
        Release(scene, at);
        Assert.Equal(Accent(picker, "Cobalt"), picker.Color);
        Assert.Equal(Accent(picker, "Cobalt"), Assert.IsAssignableFrom<ISolidColorBrush>(swatch.Background).Color);
        flyout.Hide();
        Settle();
    }
    // #291: on the Pixel 8's 411.43-wide view the flyout's headers started at the screen's edge. A Standard flyout gives
    // its first tab stop the focus as it opens: the selected "palette" header, which the flyout's ScrollViewer brought
    // into view, and the header row took the request, panning 17.5 so that "spectrum" lost its margin. The picker's
    // flyout is Transient, so it opens without taking the focus: the row opens unpanned, its first header at
    // CornflowerPlainTabHeaderMargin as on the page's own view. A tap below it still closes it.
    [AvaloniaFact]
    public void The_Flyouts_Headers_Open_At_The_Margin_On_A_Narrow_Phone()
    {
        using var clock = new TestClock();
        var picker = new ColorPicker { Color = Colors.Orange };
        using var scene = new Scene(new StackPanel { Children = { picker } }, width: 411.43, height: 914.29, scaling: 2.625, themes: Themes);
        Settle();

        var flyout = Assert.IsType<Flyout>(Part<DropDownButton>(picker, "PART_DropDownButton").Flyout);
        flyout.ShowAt(picker);
        Settle();
        clock.At(1000);
        Settle();
        var view = Assert.IsType<ColorView>(flyout.Content);
        var tabs = Part<TabControl>(view, "PART_TabControl");
        var row = Part<ScrollViewer>(tabs, "PART_ScrollViewer");
        var headers = tabs.Items.Cast<TabItem>().ToArray();
        Assert.True(row.Extent.Width > row.Viewport.Width, "the row isn't wider than the view, so nothing could pan it");
        Assert.True(headers[1].TranslatePoint(new Point(headers[1].Bounds.Width, 0), row)!.Value.X > row.Viewport.Width,
            "the palette header fits, so its focus wouldn't pan the row");

        Assert.Equal(0, row.Offset.X);
        Near(Resource<Thickness>(view, "CornflowerPlainTabHeaderMargin").Left, headers[0].TranslatePoint(default, scene.Window)!.Value.X);
        Assert.DoesNotContain(scene.Window.FocusManager!.GetFocusedElement() as Visual, view.GetVisualDescendants());

        var below = view.TranslatePoint(new Point(view.Bounds.Width / 2, view.Bounds.Height + 40), scene.Window)!.Value;
        scene.Window.MouseDown(below, MouseButton.Left);
        scene.Window.MouseUp(below, MouseButton.Left);
        Settle();
        clock.At(2000);
        Settle();
        Assert.False(flyout.IsOpen);
    }
}
