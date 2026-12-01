using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Cornflower.Controls;

namespace Cornflower.Tests.Controls;

/// <summary>
/// A selected list in a Hub's section keeps its scroll in the list (<see cref="ListBoxOptions.KeepsScrollInListProperty"/>,
/// #220) with the Hub round it too (#230): the Hub, which hears a handled request to bring something into view (a
/// ScrollViewer in a section may have scrolled to it already), doesn't move to the list's section for the list's own
/// scroll to an item. On the phone (<c>-Probe listintoview</c>, tools/refapp/README.md) neither the selection, at load
/// or set in code, nor <c>ScrollIntoView</c> moves anything round the list; the keyboard's focus does.
/// </summary>
public class HubListIntoViewTests
{
    /// <summary>The themes: "ListView" for the ListView's, by type, or a keyed one.</summary>
    public static TheoryData<string> Themes => ["ListView", "Wp81ListBoxTheme", "Wp81GridViewTheme"];

    /// <summary>Each theme with its selection in the list's own view (item 1) and below it (item 20).</summary>
    public static TheoryData<string, int> ThemesAndSelections => new()
    {
        { "ListView", 1 }, { "ListView", 20 },
        { "Wp81ListBoxTheme", 1 }, { "Wp81ListBoxTheme", 20 },
        { "Wp81GridViewTheme", 1 }, { "Wp81GridViewTheme", 20 },
    };

    /// <summary>A Hub of three sections, the second holding a list of 30 items, 300 tall, with one selected before it loads.</summary>
    private sealed class Page : IDisposable
    {
        private readonly Scene _scene;

        /// <param name="theme">One of <see cref="Themes"/>.</param>
        /// <param name="firstHeight">The window's height at the first layout: short, as Android's first is.</param>
        /// <param name="selected">The item selected before the list loads.</param>
        /// <param name="item">What an item holds; its text by default.</param>
        public Page(string theme, double firstHeight = 60, int selected = 20, Func<string, Control>? item = null)
        {
            List = new ListBox
            {
                ItemsSource = Enumerable.Range(0, 30).Select(i => $"item {i}").ToList(),
                SelectedIndex = selected,
                Height = 300,
            };
            if (theme != "ListView")
                List.Bind(StyledElement.ThemeProperty, List.GetResourceObservable(theme));
            if (item is not null)
                List.ItemTemplate = new FuncDataTemplate<string>((s, _) => item(s));
            else if (theme == "Wp81GridViewTheme")
                List.ItemTemplate = new FuncDataTemplate<string>((s, _) =>
                    new Border { Width = 120, Height = 120, Child = new TextBlock { Text = s } });
            Hub = HubTests.Stage.Make(3);
            Hub.Sections[1].ContentTemplate = new FuncDataTemplate<object?>((_, _) => List);
            _scene = new Scene(Hub, height: firstHeight);
            Settle();
            Hub.Entrance.Finish();
            Window.Height = Scene.ReferenceHeight;
            Settle();
        }

        public Hub Hub { get; }

        public ListBox List { get; }

        public Window Window => _scene.Window;

        /// <summary>How far the Hub has moved from its first section, as the sections are drawn.</summary>
        public double Offset => Hub.SectionStarts[1] - Hub.Sections[1].TranslatePoint(default, Hub)!.Value.X;

        public ScrollViewer Inner => List.GetVisualDescendants().OfType<ScrollViewer>().First(v => v.TemplatedParent == List);

        public ListBoxItem Item(int i) => Assert.IsType<ListBoxItem>(List.ContainerFromIndex(i));

        public void Settle()
        {
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }

        public void Dispose() => _scene.Dispose();
    }

    // Android's first layout of a page is short (60 here), then the full height. Avalonia's scroll to the selection,
    // whether the list's own ScrollViewer needn't move (item 1) or moves (item 20), reached the Hub, which moved to the
    // list's section. The phone's Hub stays on its first.
    [AvaloniaTheory]
    [MemberData(nameof(ThemesAndSelections))]
    public void A_Selected_List_In_The_Second_Section_Leaves_The_Hub_On_Its_First_After_A_Short_First_Layout(string theme, int selected)
    {
        using var page = new Page(theme, selected: selected);

        Assert.Equal(0, page.Offset, 0.01);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void A_Selection_Or_ScrollIntoView_From_Code_Leaves_The_Hub_On_Its_First_Section(string theme)
    {
        using var page = new Page(theme, firstHeight: Scene.ReferenceHeight, selected: -1);
        Assert.Equal(0, page.Offset, 0.01);

        page.List.SelectedIndex = 1;
        page.Settle();
        Assert.Equal(0, page.Offset, 0.01);

        page.List.SelectedIndex = 25;
        page.Settle();
        Assert.Equal(0, page.Offset, 0.01);
        Assert.True(page.Inner.Offset.Y > 0, "the list didn't scroll to its selection");

        page.Inner.Offset = default;
        page.Settle();
        page.List.ScrollIntoView(28);
        page.Settle();
        Assert.Equal(0, page.Offset, 0.01);
        Assert.True(page.Inner.Offset.Y > 0, "the list didn't scroll to the item");
    }

    // A list with KeepsScrollInList turned off is Avalonia's: its scroll to its selection brings its section.
    [AvaloniaFact]
    public void A_List_That_Doesnt_Keep_Its_Scroll_Brings_The_Section_For_Its_Selection()
    {
        using var page = new Page("ListView", firstHeight: Scene.ReferenceHeight, selected: -1);
        ListBoxOptions.SetKeepsScrollInList(page.List, false);

        page.List.SelectedIndex = 1;
        page.Settle();

        Assert.Equal(HubReadings.SectionWidth, page.Offset, 0.01);
    }

    // What the list doesn't stop still brings its section: the list's own request, and a control inside an item.
    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void The_Lists_Own_Request_And_A_Control_In_An_Item_Still_Bring_The_Section(string theme)
    {
        using (var page = new Page(theme, firstHeight: Scene.ReferenceHeight, selected: -1))
        {
            page.List.BringIntoView();
            page.Settle();
            Assert.Equal(HubReadings.SectionWidth, page.Offset, 0.01);
        }

        using (var page = new Page(theme, firstHeight: Scene.ReferenceHeight, selected: -1,
                   item: s => new Button { Content = s, Width = 120, Height = 60 }))
        {
            page.Item(0).GetVisualDescendants().OfType<Button>().Single().BringIntoView();
            page.Settle();
            Assert.Equal(HubReadings.SectionWidth, page.Offset, 0.01);
        }
    }

    // The keyboard's focus is let through by the list (FocusState.Keyboard brings the item into view round it on the
    // phone): an item Tab focuses brings its section.
    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void An_Item_The_Keyboard_Focuses_Brings_The_Section(string theme)
    {
        using var page = new Page(theme, firstHeight: Scene.ReferenceHeight, selected: -1);

        page.Item(1).Focus(NavigationMethod.Tab);
        page.Settle();

        Assert.Equal(HubReadings.SectionWidth, page.Offset, 0.01);
    }

    // An arrow key is the keyboard too, though Avalonia's ListBox moves the focus with no method: the item it focuses
    // brings its section.
    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void An_Item_An_Arrow_Key_Focuses_Brings_The_Section(string theme)
    {
        using var page = new Page(theme, firstHeight: Scene.ReferenceHeight, selected: -1);
        page.Item(0).Focus();
        page.Settle();
        Assert.Equal(0, page.Offset, 0.01);

        var (key, physical) = theme == "Wp81GridViewTheme" ? (Key.Right, PhysicalKey.ArrowRight) : (Key.Down, PhysicalKey.ArrowDown);
        page.Window.KeyPress(key, RawInputModifiers.None, physical, null);
        page.Window.KeyRelease(key, RawInputModifiers.None, physical, null);
        page.Settle();

        Assert.Same(page.Item(1), page.Window.FocusManager!.GetFocusedElement());
        Assert.Equal(HubReadings.SectionWidth, page.Offset, 0.01);
    }

    // A press focuses the item, and its request stays in the list as the page's does (#229): a press on an item in the
    // second section, where it peeks in, leaves the Hub on its first. The phone's Hub under a press wasn't read.
    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void A_Press_On_An_Item_Where_The_Section_Peeks_In_Leaves_The_Hub_On_Its_First_Section(string theme)
    {
        using var page = new Page(theme, firstHeight: Scene.ReferenceHeight, selected: -1,
            item: s => new Border { Width = 300, Height = 60, Background = Brushes.Transparent, Child = new TextBlock { Text = s } });
        var at = page.Item(0).TranslatePoint(new Point(10, 10), page.Window)!.Value;
        Assert.InRange(at.X, 405, Scene.ReferenceWidth);                     // on screen, in the second section's edge

        page.Window.MouseDown(at, MouseButton.Left);
        page.Window.MouseUp(at, MouseButton.Left);
        page.Settle();

        Assert.Same(page.Item(0), page.Window.FocusManager!.GetFocusedElement());
        Assert.Equal(0, page.Offset, 0.01);
    }

    // An item focused from code is brought into view in the list alone, as the phone's Programmatic brings nothing.
    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void An_Item_Focused_From_Code_Leaves_The_Hub_On_Its_First_Section(string theme)
    {
        using var page = new Page(theme, firstHeight: Scene.ReferenceHeight, selected: -1);

        page.Item(1).Focus();
        page.Settle();

        Assert.Equal(0, page.Offset, 0.01);
    }
}
