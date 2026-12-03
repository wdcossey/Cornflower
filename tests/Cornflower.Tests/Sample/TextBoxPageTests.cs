using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Cornflower.Controls;
using Cornflower.Sample;
using Cornflower.Sample.Pages;
using Cornflower.Tests.Controls;
using Cornflower.Themes.Wp81;

namespace Cornflower.Tests.Sample;

/// <summary>The sample's TextBox page: in the catalogue by #36, every TextBox on it the theme's, its header, and what is typed shown.</summary>
public class TextBoxPageTests
{
    [AvaloniaFact]
    public void The_Page_Is_In_The_Catalogue_After_The_ProgressBar_Page()
    {
        var pages = SampleShell.Pages.ToList();
        var entry = Assert.Single(pages, page => page.Type == typeof(TextBoxPage));
        Assert.Equal("textbox", entry.Title);
        Assert.True(pages.IndexOf(entry) > pages.FindIndex(page => page.Type == typeof(ProgressBarPage)));
    }

    [AvaloniaFact]
    public void Every_TextBox_On_The_Page_Has_The_Phones_Template()
    {
        var page = new TextBoxPage();
        using var scene = new Scene(page);

        var boxes = page.GetVisualDescendants().OfType<TextBox>().ToList();
        Assert.Equal(8, boxes.Count);
        Assert.All(boxes, box => Assert.Contains(box.GetVisualDescendants(), v => v is Border { Name: "BorderElement" }));
        Assert.Equal(3, boxes.Count(b => !b.IsEnabled));
    }

    [AvaloniaFact]
    public void The_Header_Shows_The_Pages_Title()
    {
        var page = new TextBoxPage();
        using var scene = new Scene(page);

        Assert.Equal("textbox", page.FindControl<SamplePageHeader>("Header")!.Title);
    }

    [AvaloniaFact]
    public void The_First_TextBoxs_Header_Is_Shown_And_What_Is_Typed_Follows_It()
    {
        var page = new TextBoxPage();
        using var scene = new Scene(page);
        var name = page.FindControl<TextBox>("YourName")!;
        var state = page.FindControl<TextBlock>("State")!;

        Assert.Contains(name.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "name");
        Assert.Equal("-", state.Text);

        Assert.True(name.Focus());
        scene.Window.KeyTextInput("Ada");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Ada", state.Text);       // read from the TextBox, not typed in

        name.Text = "";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("-", state.Text);
    }

    // #179: the page's last box, scrolled to and tapped, moves up as the keyboard comes (until its caret clears it, #201)
    // and goes back down after it.
    [AvaloniaFact]
    public void The_Last_Box_Moves_Up_Over_The_Keyboard_And_Back()
    {
        var keyboardOf = PhoneSuggestionList.KeyboardOf;
        var keyboard = new AutoSuggestBoxTests.FakeKeyboard();
        PhoneSuggestionList.KeyboardOf = keyboard.For;
        // Where it goes, not how it slides there (KeyboardPanTests).
        using var config = new ConfigScope();
        CornflowerConfig.KeyboardPanSlide = TimeSpan.Zero;
        try
        {
            var page = new TextBoxPage();
            using var scene = new Scene(page);
            var low = page.FindControl<TextBox>("Low")!;
            page.GetVisualDescendants().OfType<ScrollViewer>().First().ScrollToEnd();
            Dispatcher.UIThread.RunJobs();
            var rest = low.TranslatePoint(default, scene.Window)!.Value.Y;

            Assert.True(low.Focus());
            keyboard.Show(AutoSuggestBoxReadings.Keyboard);

            Behaviours.KeyboardPanTests.AssertLineAtTop(AutoSuggestBoxReadings.Keyboard.Top, Behaviours.KeyboardPanTests.CaretBottomIn(low, scene.Window));

            keyboard.Hide();
            Assert.Equal(rest, low.TranslatePoint(default, scene.Window)!.Value.Y, 0.01);
        }
        finally
        {
            PhoneSuggestionList.KeyboardOf = keyboardOf;
        }
    }

    // #232, the Pixel's steps: the `message` box focused with the caret before "keyboard", the keyboard up in portrait,
    // then the phone turned. In landscape the page's view is shorter, and the box was left below it: the page moved for
    // the caret all the same, and the box stayed cut off. Now the page's ScrollViewer brings the caret's line into its
    // view and the page moves for the rest, the line at the landscape keyboard's top.
    [AvaloniaFact]
    public void Turned_With_The_Keyboard_Up_The_Message_Box_Stays_In_Sight()
    {
        var keyboardOf = PhoneSuggestionList.KeyboardOf;
        var keyboard = new AutoSuggestBoxTests.FakeKeyboard();
        PhoneSuggestionList.KeyboardOf = keyboard.For;
        using var config = new ConfigScope();
        CornflowerConfig.KeyboardPanSlide = TimeSpan.Zero;
        try
        {
            var page = new TextBoxPage();
            using var scene = new Scene(page);
            var lines = page.FindControl<TextBox>("Lines")!;
            var scroll = page.GetVisualDescendants().OfType<ScrollViewer>().First();
            Assert.True(lines.Focus());
            lines.CaretIndex = lines.Text!.IndexOf("keyboard", StringComparison.Ordinal);
            keyboard.Show(AutoSuggestBoxReadings.Keyboard);
            Dispatcher.UIThread.RunJobs();
            Assert.True(Behaviours.KeyboardPanTests.CaretBottomIn(lines, scene.Window) <= AutoSuggestBoxReadings.Keyboard.Top + 0.01);

            var landscape = new Rect(0, 200, 800, 250);
            keyboard.Cover(landscape);
            scene.Window.Width = 800;
            scene.Window.Height = 450;
            Dispatcher.UIThread.RunJobs();

            var inView = Behaviours.KeyboardPanTests.CaretBottomIn(lines, scroll);
            Assert.InRange(inView, 0, scroll.Viewport.Height + 1 / 2.4);
            Behaviours.KeyboardPanTests.AssertLineAtTop(landscape.Top, Behaviours.KeyboardPanTests.CaretBottomIn(lines, scene.Window));
        }
        finally
        {
            PhoneSuggestionList.KeyboardOf = keyboardOf;
        }
    }
}
