using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Simple;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Cornflower.Controls;
using Cornflower.Themes.Wp81;
using Cornflower.Themes.Wp81.DataGrid;
using static Cornflower.Tests.Controls.PlainParts;

namespace Cornflower.Tests.Controls;

/// <summary>
/// The plain DataGrid, DataGridRow, DataGridCell, DataGridColumnHeader, DataGridRowHeader and DataGridRowGroupHeader
/// (ADR 0007, #243), in Cornflower.Themes.Wp81.DataGrid, read as batch 9's TableView: no box and no grid lines, the
/// rule under each row and under the headers, the phone's touch height and the body's type in the rows, small print in
/// the headers with a chevron for the sort, the cells' text where their headers' starts, the tilt on the row and the
/// accent for a selected row's text, editing in Wp81's TextBox and CheckBox, a group's heading in the group header's
/// type, and a selection that never moves the page. With no theme for them the DataGrid's parts have no template, so
/// these fail without the themes.
/// </summary>
public class DataGridTests
{
    public sealed class Item(string name, string size, string kind, bool done = false)
    {
        public string Name { get; set; } = name;
        public string Size { get; set; } = size;
        public string Kind { get; set; } = kind;
        public bool Done { get; set; } = done;
    }

    private static ThemeVariant Variant(string variant) => variant == "dark" ? ThemeVariant.Dark : ThemeVariant.Light;

    private static IStyle[] Themes => [new SimpleTheme(), new Wp81Theme(), new Wp81DataGridTheme()];

    private static List<Item> Items(int rows) =>
        Enumerable.Range(0, rows).Select(i => new Item("file " + i, i + " KB", i % 3 == 0 ? "text" : "image")).ToList();

    private static DataGrid Grid(int rows = 3, bool checkBoxes = false)
    {
        var grid = new DataGrid
        {
            Width = 360,
            Columns =
            {
                new DataGridTextColumn { Header = "name", Width = new DataGridLength(1, DataGridLengthUnitType.Star), Binding = new Binding(nameof(Item.Name)) },
                new DataGridTextColumn { Header = "size", Width = new DataGridLength(90), Binding = new Binding(nameof(Item.Size)) },
            },
            ItemsSource = Items(rows),
        };
        grid.Columns.Add(checkBoxes
            ? new DataGridCheckBoxColumn { Header = "done", Width = new DataGridLength(90), Binding = new Binding(nameof(Item.Done)) }
            : new DataGridTextColumn { Header = "kind", Width = new DataGridLength(90), Binding = new Binding(nameof(Item.Kind)) });
        return grid;
    }

    private static Scene Show(Control content, ThemeVariant? variant = null) => new(content, variant, themes: Themes);

    // An app's own type and colour round the grid, so what the themes set can't come from the window's.
    private static Border Host(Control child)
    {
        var host = new Border { Child = child };
        TextElement.SetFontFamily(host, new FontFamily("Arial"));
        TextElement.SetFontSize(host, 12);
        TextElement.SetForeground(host, Brushes.Red);
        return host;
    }

    private static DataGridRow Row(DataGrid grid, int index) =>
        grid.GetVisualDescendants().OfType<DataGridRow>().Single(row => row.IsVisible && row.Index == index);

    private static DataGridCell[] Cells(DataGridRow row) =>
        row.GetVisualDescendants().OfType<DataGridCell>().Where(cell => cell.Content is not null).ToArray();

    private static DataGridColumnHeader[] Headers(DataGrid grid) =>
        Part<DataGridColumnHeadersPresenter>(grid, "PART_ColumnHeadersPresenter").GetVisualChildren()
            .OfType<DataGridColumnHeader>().Where(header => header.Content is not null).OrderBy(header => header.Bounds.X).ToArray();

    private static TextBlock Text(DataGridCell cell) => Assert.IsType<TextBlock>(cell.Content);

    // A part of a group's heading inside its presenter's content, where the template doesn't set its templated parent.
    private static T Heading<T>(DataGridRowGroupHeader heading, string name) where T : Control =>
        heading.GetVisualDescendants().OfType<T>().First(part => part.Name == name);

    private static ContentPresenter Presenter(TemplatedControl control) => Part<ContentPresenter>(control, "PART_ContentPresenter");

    // Layout rounds to the device pixel.
    private static void Near(double expected, double actual) =>
        Assert.InRange(actual, expected - 1 / Scene.ReferenceScaling, expected + 1 / Scene.ReferenceScaling);

    private static double X(Visual part, Visual to) => part.TranslatePoint(default, to)!.Value.X;

    [AvaloniaTheory]
    [InlineData("dark")]
    [InlineData("light")]
    public void The_Grid_Draws_No_Box_And_No_Grid_Lines_Over_The_Page(string variant)
    {
        var grid = Grid();
        grid.GridLinesVisibility = DataGridGridLinesVisibility.All;
        using var scene = Show(Host(grid), Variant(variant));

        var border = Part<Border>(grid, "PART_Border");
        Assert.Null(border.BorderBrush);
        Assert.Equal(new Thickness(0), border.BorderThickness);
        Assert.Equal(new Thickness(0), grid.Padding);
        Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(grid.Background).Color);
        Assert.Same(Resource<IBrush>(grid, "PhoneForegroundBrush"), grid.Foreground);
        Assert.Equal(DataGridHeadersVisibility.Column, grid.HeadersVisibility);
        Assert.Equal(ScrollBarVisibility.Auto, grid.HorizontalScrollBarVisibility);
        Assert.Equal(ScrollBarVisibility.Auto, grid.VerticalScrollBarVisibility);

        // The headers' strip: no fill, the row's rule under it, as tall as the headers.
        var rule = Part<Border>(grid, "PART_HeaderRule");
        Assert.Equal(new Thickness(0, 0, 0, 1.5), rule.BorderThickness);
        Assert.Same(Resource<IBrush>(grid, "PhoneLowBrush"), rule.BorderBrush);
        Assert.Null(rule.Background);
        Near(Headers(grid)[0].Bounds.Height, rule.Bounds.Height);
        Assert.All(Headers(grid), header => Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(header.Background).Color));

        // No grid lines, even asked for: the rows' rules are the only lines.
        Assert.DoesNotContain(grid.GetVisualDescendants().OfType<Rectangle>(), line => line.Name is "PART_RightGridLine" or "PART_BottomGridLine");

        // A row's background is the grid's RowBackground: Transparent, or the app's.
        Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(Part<Border>(Row(grid, 0), "PART_Row").Background).Color);
        grid.RowBackground = Brushes.Green;
        Dispatcher.UIThread.RunJobs();
        Assert.Same(Brushes.Green, Part<Border>(Row(grid, 0), "PART_Row").Background);
    }

    // No headers asked for: no rule either.
    [AvaloniaFact]
    public void With_No_Column_Headers_There_Is_No_Rule_Above_The_Rows()
    {
        var grid = Grid();
        grid.HeadersVisibility = DataGridHeadersVisibility.None;
        using var scene = Show(Host(grid));

        Assert.False(Part<Border>(grid, "PART_HeaderRule").IsVisible);
    }

    // The row: Wp81PlainRowTheme's rule (0,0,0,1.5 in PhoneLowBrush) at the phone's 57.5, its cells in the body's type,
    // centred, with the tilt on PART_Root inside the untilted row.
    [AvaloniaTheory]
    [InlineData("dark")]
    [InlineData("light")]
    public void A_Row_Is_The_Plain_Row(string variant)
    {
        var grid = Grid();
        using var scene = Show(Host(grid), Variant(variant));

        var item = Row(grid, 0);
        var row = Part<Border>(item, "PART_Row");
        Assert.Same(Resource<ControlTheme>(item, "Wp81PlainRowTheme"), row.Theme);
        Assert.Equal(new Thickness(0, 0, 0, 1.5), row.BorderThickness);
        Assert.Same(Resource<IBrush>(item, "PhoneLowBrush"), row.BorderBrush);
        Near(57.5, row.Bounds.Height);
        Assert.Equal(new Thickness(0), row.Padding);

        var text = Text(Cells(item)[0]);
        Assert.Equal(18.14, text.FontSize);
        Assert.Equal(Resource<FontFamily>(item, "PhoneFontFamilyNormal"), text.FontFamily);
        Assert.Same(Resource<IBrush>(item, "PhoneForegroundBrush"), text.Foreground);
        // Centred in the row's height, at its own line's height.
        Assert.InRange(text.Bounds.Height, 1, 30);
        Near((57.5 - 1.5 - text.Bounds.Height) / 2, text.TranslatePoint(default, row)!.Value.Y);

        Assert.True(Tilt.GetIsEnabled(item));
        Assert.Same(Part<DataGridFrozenGrid>(item, "PART_Root"), Tilt.TargetOf(item));
    }

    // No box round a cell; its text starts at the page's edge in the first column, and where its header's does in each,
    // with 9.5 after it.
    [AvaloniaFact]
    public void A_Cells_Text_Starts_Where_Its_Headers_Does()
    {
        var grid = Grid();
        using var scene = Show(Host(grid));

        var cells = Cells(Row(grid, 0));
        var headers = Headers(grid);
        Assert.Equal(3, headers.Length);
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(new Thickness(0, 0, 9.5, 0), cells[i].Padding);
            Assert.Equal(new Thickness(0, 0, 9.5, 0), Presenter(cells[i]).Padding);
            Assert.Equal(new Thickness(0), cells[i].BorderThickness);
            Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(cells[i].Background).Color);
            Near(X(Presenter(headers[i]).Child!, grid), X(Text(cells[i]), grid));
        }
        Near(0, X(Text(cells[0]), grid));
        Near(270, X(Text(cells[2]), grid));
        Near(270 - 9.5, X(Text(cells[1]), grid) + Text(cells[1]).Bounds.Width);
    }

    // An app's Padding goes round the headers and the rows both, so a cell's text still starts where its header's does.
    [AvaloniaFact]
    public void With_A_Padding_The_Cells_Stay_Under_Their_Headers()
    {
        var grid = Grid();
        grid.Padding = new Thickness(12, 0);
        using var scene = Show(Host(grid));

        var cells = Cells(Row(grid, 0));
        var headers = Headers(grid);
        for (var i = 0; i < 3; i++)
            Near(X(Presenter(headers[i]).Child!, grid), X(Text(cells[i]), grid));
        Near(12, X(Text(cells[0]), grid));
    }

    // A header is small print: Wp81's header presenter (16, PhoneMidBrush, not bold), no fill, the table's padding,
    // no tilt and no sort glyph while unsorted.
    [AvaloniaTheory]
    [InlineData("dark")]
    [InlineData("light")]
    public void A_Header_Is_Small_Print(string variant)
    {
        var grid = Grid();
        using var scene = Show(Host(grid), Variant(variant));

        var header = Headers(grid)[0];
        var presenter = Presenter(header);
        Assert.Same(Resource<ControlTheme>(header, "Wp81HeaderContentPresenterTheme"), presenter.Theme);
        Assert.Equal(16, presenter.FontSize);
        Assert.Equal(FontWeight.Normal, presenter.FontWeight);
        Assert.Equal(Resource<FontFamily>(header, "PhoneFontFamilyNormal"), presenter.FontFamily);
        Assert.Same(Resource<IBrush>(header, "PhoneMidBrush"), presenter.Foreground);
        Assert.Same(Resource<IBrush>(header, "PhoneMidBrush"), header.Foreground);
        Assert.Equal(new Thickness(0, 4.8, 9.5, 4.8), header.Padding);
        Assert.Equal(VerticalAlignment.Center, header.VerticalContentAlignment);
        Near(4.8, presenter.TranslatePoint(default, header)!.Value.Y);
        Assert.False(Tilt.GetIsEnabled(header));
        Assert.False(Part<LucideIcon>(header, "SortIcon").IsVisible);
    }

    // A tap on a sortable column's header sorts it, and its chevron shows the way: up ascending, down descending, 9.5
    // after the text, in the header's colour.
    [AvaloniaFact]
    public void A_Sorted_Columns_Header_Shows_A_Chevron()
    {
        var grid = Grid();
        using var scene = Show(Host(grid));

        var header = Headers(grid)[1];
        var icon = Part<LucideIcon>(header, "SortIcon");
        Release(scene, Press(scene, header));

        Assert.Contains(":sortascending", header.Classes);
        Assert.True(icon.IsVisible);
        Assert.Equal(LucideIconKind.ChevronUp, icon.Kind);
        Assert.Equal(new Thickness(9.5, 0, 0, 0), icon.Margin);
        Near(X(Presenter(header), header) + Presenter(header).Bounds.Width + 9.5, X(icon, header));
        Assert.Same(Resource<IBrush>(header, "PhoneMidBrush"), icon.Foreground);

        Release(scene, Press(scene, header));
        Assert.Contains(":sortdescending", header.Classes);
        Assert.True(icon.IsVisible);
        Assert.Equal(LucideIconKind.ChevronDown, icon.Kind);
    }

    // A tap selects the row: its text is the accent, with no fill; disabled, PhoneDisabledBrush; the others keep theirs.
    [AvaloniaTheory]
    [InlineData("dark")]
    [InlineData("light")]
    public void Selected_Its_Text_Is_The_Accent(string variant)
    {
        var grid = Grid();
        using var scene = Show(Host(grid), Variant(variant));
        Row(grid, 2).IsEnabled = false;
        Dispatcher.UIThread.RunJobs();

        Release(scene, Press(scene, Row(grid, 1)));

        Assert.Equal(1, grid.SelectedIndex);
        var selected = Row(grid, 1);
        Assert.Same(Resource<IBrush>(selected, "PhoneAccentBrush"), Text(Cells(selected)[0]).Foreground);
        Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(Part<Border>(selected, "PART_Row").Background).Color);
        Assert.Same(Resource<IBrush>(selected, "PhoneForegroundBrush"), Text(Cells(Row(grid, 0))[0]).Foreground);
        Assert.Same(Resource<IBrush>(selected, "PhoneDisabledBrush"), Text(Cells(Row(grid, 2))[0]).Foreground);
    }

    [AvaloniaFact]
    public void A_Press_Tilts_The_Row()
    {
        var grid = Grid();
        using var scene = Show(Host(grid));

        var at = Press(scene, Row(grid, 1));

        Assert.NotEqual(TiltState.Rest, Tilt.Current(Row(grid, 1)));
        Assert.Equal(TiltState.Rest, Tilt.Current(Row(grid, 0)));
        Release(scene, at);
    }

    // A row header, shown when the app asks for it: the row's Header in the row's type and colour, 9.5 after it,
    // nothing drawn of its own; selected, the accent with the cells.
    [AvaloniaFact]
    public void A_Row_Header_Is_The_Rows_First_Column()
    {
        var grid = Grid();
        grid.HeadersVisibility = DataGridHeadersVisibility.All;
        grid.LoadingRow += (_, e) => e.Row.Header = "#" + e.Row.Index;
        using var scene = Show(Host(grid));

        var header = Part<DataGridRowHeader>(Row(grid, 0), "PART_RowHeader");
        Assert.True(header.IsVisible);
        Assert.Equal(new Thickness(0, 0, 9.5, 0), Presenter(header).Padding);
        Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(header.Background).Color);
        var text = Assert.IsAssignableFrom<TextBlock>(Presenter(header).Child);
        Assert.Equal("#0", text.Text);
        Assert.Equal(18.14, text.FontSize);
        Assert.Same(Resource<IBrush>(header, "PhoneForegroundBrush"), text.Foreground);
        Assert.InRange(text.Bounds.Height, 1, 30);
        Near((57.5 - 1.5 - text.Bounds.Height) / 2, text.TranslatePoint(default, Row(grid, 0))!.Value.Y);
        Near(text.Bounds.Width + 9.5, X(Text(Cells(Row(grid, 0))[0]), Row(grid, 0)));
        // The column headers stay over their cells, beside the corner over the row headers.
        Near(X(Text(Cells(Row(grid, 0))[0]), grid), X(Presenter(Headers(grid)[0]).Child!, grid));

        grid.SelectedIndex = 0;
        Dispatcher.UIThread.RunJobs();
        Assert.Same(Resource<IBrush>(header, "PhoneAccentBrush"), text.Foreground);
    }

    // An edit is in Wp81's TextBox, across the column, and commits to the item.
    [AvaloniaFact]
    public void A_Text_Cell_Is_Edited_In_Wp81s_TextBox()
    {
        var grid = Grid();
        var items = (List<Item>)grid.ItemsSource!;
        using var scene = Show(Host(grid));

        grid.SelectedIndex = 1;
        grid.CurrentColumn = grid.Columns[0];
        Assert.True(grid.BeginEdit());
        Dispatcher.UIThread.RunJobs();

        var box = Assert.IsType<TextBox>(Cells(Row(grid, 1))[0].Content);
        Part<Border>(box, "BorderElement");
        Near(360 - 180 - 9.5, box.Bounds.Width);
        box.Text = "renamed";
        Assert.True(grid.CommitEdit());
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("renamed", items[1].Name);
    }

    // A check box column's CheckBox is Wp81's, fitted to its cell (no 168 MinWidth), centred in it, and one tap on it
    // toggles the item (#298).
    [AvaloniaFact]
    public void A_Check_Box_Cell_Holds_Wp81s_CheckBox_Inside_The_Cell()
    {
        var grid = Grid(checkBoxes: true);
        var items = (List<Item>)grid.ItemsSource!;
        using var scene = Show(Host(grid));

        var cell = Cells(Row(grid, 1))[2];
        var box = Assert.IsType<CheckBox>(cell.Content);
        Part<Border>(box, "CheckBackground");
        Assert.Equal(0, box.MinWidth);
        Assert.InRange(X(box, cell), 0, cell.Bounds.Width);
        Near((cell.Bounds.Width - 9.5 - box.Bounds.Width) / 2, X(box, cell));

        Release(scene, Press(scene, box));
        Assert.True(grid.CommitEdit());
        Dispatcher.UIThread.RunJobs();
        Assert.True(items[1].Done);
    }

    private static DataGrid Grouped(DataGridCollectionView view, bool counts = false)
    {
        var grid = Grid();
        grid.ItemsSource = view;
        if (counts)
            grid.LoadingRowGroup += (_, e) =>
            {
                e.RowGroupHeader.IsPropertyNameVisible = true;
                e.RowGroupHeader.IsItemCountVisible = true;
            };
        return grid;
    }

    // A group's heading: the key in the group header's type (Wp81PlainGroupHeaderTheme, 23.73 SemiLight in
    // PhoneMidBrush) after the tree's chevron in its 38.5, the phone's touch height, the tilt on a press, and a tap on
    // the chevron closes the group and turns it.
    [AvaloniaTheory]
    [InlineData("dark")]
    [InlineData("light")]
    public void A_Groups_Heading_Is_A_Group_Header(string variant)
    {
        var view = new DataGridCollectionView(Items(6));
        view.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(Item.Kind)));
        var grid = Grouped(view);
        using var scene = Show(Host(grid), Variant(variant));

        var heading = grid.GetVisualDescendants().OfType<DataGridRowGroupHeader>().First();
        Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(heading.Background).Color);
        Near(57.5, heading.Bounds.Height);
        var presenter = Part<ContentPresenter>(heading, "PART_HeadingPresenter");
        Assert.Same(Resource<ControlTheme>(heading, "Wp81PlainGroupHeaderTheme"), presenter.Theme);
        var key = Heading<TextBlock>(heading, "KeyText");
        Assert.Equal("text", key.Text);
        Assert.Equal(23.73, key.FontSize);
        Assert.Equal(Resource<FontFamily>(heading, "PhoneFontFamilySemiLight"), key.FontFamily);
        Assert.Same(Resource<IBrush>(heading, "PhoneMidBrush"), key.Foreground);
        Assert.False(Heading<TextBlock>(heading, "PART_PropertyNameElement").IsVisible);
        Assert.False(Heading<TextBlock>(heading, "PART_ItemCountElement").IsVisible);

        var expander = Part<ToggleButton>(heading, "PART_ExpanderButton");
        Assert.Same(Resource<ControlTheme>(heading, "Wp81PlainHeaderToggleButtonTheme"), expander.Theme);
        Near(38.5, expander.Bounds.Width);
        Near(38.5, X(key, heading));
        var chevron = Part<LucideIcon>(heading, "Chevron");
        Assert.Equal(LucideIconKind.ChevronDown, chevron.Kind);
        Assert.Same(Resource<IBrush>(heading, "PhoneMidBrush"), chevron.Foreground);

        Assert.True(Tilt.GetIsEnabled(heading));
        Assert.Same(Part<Panel>(heading, "PART_TiltTarget"), Tilt.TargetOf(heading));
        var at = Press(scene, key);
        Assert.NotEqual(TiltState.Rest, Tilt.Current(heading));
        Release(scene, at);

        Assert.False(expander.Focusable);
        Assert.False(expander.IsTabStop);
        Release(scene, Press(scene, expander));
        Assert.DoesNotContain(":expanded", heading.Classes);
        Assert.Same(grid, Assert.IsAssignableFrom<Avalonia.Input.IFocusManager>(scene.Window.FocusManager).GetFocusedElement());
        Assert.Equal(LucideIconKind.ChevronRight, chevron.Kind);
    }

    // With the property's name and the count shown, the three stand 9.5 apart in the heading's type.
    [AvaloniaFact]
    public void A_Groups_Name_Key_And_Count_Stand_Apart()
    {
        var view = new DataGridCollectionView(Items(6));
        view.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(Item.Kind)));
        var grid = Grouped(view, counts: true);
        using var scene = Show(Host(grid));

        var heading = grid.GetVisualDescendants().OfType<DataGridRowGroupHeader>().First();
        var name = Heading<TextBlock>(heading, "PART_PropertyNameElement");
        var key = Heading<TextBlock>(heading, "KeyText");
        var count = Heading<TextBlock>(heading, "PART_ItemCountElement");
        Assert.Equal("Kind:", name.Text);
        Assert.Equal("(2 Items)", count.Text);
        Assert.Equal(23.73, count.FontSize);
        Near(X(name, heading) + name.Bounds.Width + 9.5, X(key, heading));
        Near(X(key, heading) + key.Bounds.Width + 9.5, X(count, heading));
    }

    private static ScrollViewer OnAPage(DataGrid grid) =>
        new() { Height = 200, Content = new StackPanel { Children = { new Border { Height = 600 }, grid } } };

    // The phone's lists never move the page for a selection (#220, #251, #252, #264): a grid with a row selected low on
    // a page doesn't scroll the page to it at load, nor when a row is selected from code, nor when one is tapped.
    [AvaloniaFact]
    public void A_Selection_Doesnt_Scroll_The_Page()
    {
        var grid = Grid(20);
        grid.SelectedIndex = 15;
        var page = OnAPage(grid);
        using var scene = Show(new StackPanel { Children = { page } });
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, page.Offset.Y);

        grid.SelectedIndex = 18;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, page.Offset.Y);

        // A tap on a row half off the page's top selects it and leaves the page where it is.
        page.Offset = new Vector(0, 600 + 30 + 59 * 3 + 30);
        Dispatcher.UIThread.RunJobs();
        var offset = page.Offset.Y;
        var row = Row(grid, 3);
        var at = row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height - 10), scene.Window)!.Value;
        scene.Window.MouseDown(at, Avalonia.Input.MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Release(scene, at);
        Assert.Equal(3, grid.SelectedIndex);
        Assert.Equal(offset, page.Offset.Y);

        // An edit's TextBox, focused by code, is still brought into view: only a press's focus keeps the page still.
        grid.SelectedIndex = 18;
        grid.CurrentColumn = grid.Columns[0];
        Assert.True(grid.BeginEdit());
        Dispatcher.UIThread.RunJobs();
        Assert.True(page.Offset.Y > offset, "the edited row wasn't brought into view");
    }

    // A tap on a row in full view of a grid taller than its page selects the row and leaves the page where it is, under a
    // touch as under a mouse (#288). The press's own handler focuses the grid as it is routed: under a mouse Avalonia has
    // focused the cell just before, but under a touch it focuses only on the release, so without the press counted as
    // the pointer's the page brought the whole grid into view, its top at the page's top (250 here, 245 on the phone).
    [AvaloniaTheory]
    [InlineData("touch")]
    [InlineData("mouse")]
    public void A_Tap_On_A_Row_Of_A_Grid_Taller_Than_The_Page_Doesnt_Scroll_It(string pointer)
    {
        var grid = Grid(20);
        var page = new ScrollViewer { Height = 400, Content = new StackPanel { Children = { new Border { Height = 250 }, grid } } };
        using var scene = Show(new StackPanel { Children = { page } });
        Dispatcher.UIThread.RunJobs();
        Assert.True(grid.Bounds.Height > page.Viewport.Height, "the grid isn't taller than the page");

        var row = Row(grid, 0);
        var at = row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height / 2), scene.Window)!.Value;
        if (pointer == "touch")
        {
            var touch = scene.Window.TouchBegin(at);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, page.Offset.Y);
            scene.Window.TouchEnd(touch, at);
            Dispatcher.UIThread.RunJobs();
        }
        else
        {
            scene.Window.MouseDown(at, Avalonia.Input.MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Release(scene, at);
        }

        Assert.Equal(0, grid.SelectedIndex);
        Assert.Equal(0, page.Offset.Y);
    }

    // In a Hub too (#304): the Hub hears handled requests, as a ScrollViewer in a section takes them, and pans to the
    // section of what asks to be seen. A tap on a row of a grid whose section is partly in view leaves the Hub where it
    // is, as a list's tap does (#230).
    [AvaloniaTheory]
    [InlineData("touch")]
    [InlineData("mouse")]
    public void A_Tap_On_A_Row_Of_A_Grid_In_A_Hub_Section_Partly_In_View_Leaves_The_Hub(string pointer)
    {
        using var clock = new TestClock();
        var grid = Grid(5);
        var hub = new Hub { Header = "hub" };
        hub.Sections.Add(new HubSection
        {
            Header = "first",
            Width = 120,
            ContentTemplate = new FuncDataTemplate<object?>((_, _) => new TextBlock { Text = "first" }),
        });
        hub.Sections.Add(new HubSection { Header = "grid", ContentTemplate = new FuncDataTemplate<object?>((_, _) => grid) });
        using var scene = Show(hub);
        hub.Entrance.Finish();
        clock.At(2000);
        Dispatcher.UIThread.RunJobs();
        var section = hub.Sections[1];
        var before = section.TranslatePoint(default, scene.Window)!.Value;
        Assert.True(before.X > 0 && before.X < 300, $"the grid's section isn't partly in view: {before.X}");

        var row = Row(grid, 1);
        var at = new Point(400, row.TranslatePoint(new Point(0, row.Bounds.Height / 2), scene.Window)!.Value.Y);
        if (pointer == "touch")
        {
            var touch = scene.Window.TouchBegin(at);
            Dispatcher.UIThread.RunJobs();
            scene.Window.TouchEnd(touch, at);
            Dispatcher.UIThread.RunJobs();
        }
        else
        {
            scene.Window.MouseDown(at, Avalonia.Input.MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Release(scene, at);
        }
        for (var t = 2100; t <= 4000; t += 100)
        {
            clock.At(t);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.Equal(1, grid.SelectedIndex);
        Assert.Equal(before, section.TranslatePoint(default, scene.Window)!.Value);
    }

    // The Hub's side of it (#304): focus the keyboard moves into the grid is still brought into view, and the Hub moves
    // to the grid's section, as for any control in a section; only a press's request is kept.
    [AvaloniaFact]
    public void Focus_The_Keyboard_Moves_Into_A_Grid_In_A_Hub_Section_Partly_In_View_Brings_The_Section()
    {
        using var clock = new TestClock();
        var grid = Grid(5);
        var hub = new Hub { Header = "hub" };
        hub.Sections.Add(new HubSection
        {
            Header = "first",
            Width = 120,
            ContentTemplate = new FuncDataTemplate<object?>((_, _) => new TextBlock { Text = "first" }),
        });
        hub.Sections.Add(new HubSection { Header = "grid", ContentTemplate = new FuncDataTemplate<object?>((_, _) => grid) });
        using var scene = Show(hub);
        hub.Entrance.Finish();
        clock.At(2000);
        Dispatcher.UIThread.RunJobs();
        var section = hub.Sections[1];
        Assert.Equal(120, section.TranslatePoint(default, scene.Window)!.Value.X, 0.01);

        Assert.True(grid.Focus(Avalonia.Input.NavigationMethod.Tab));
        for (var t = 2100; t <= 4000; t += 100)
        {
            clock.At(t);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.Equal(0, section.TranslatePoint(default, scene.Window)!.Value.X, 0.01);
    }

    // Only the grid's own focus in a press is stopped: with the grid focused (as a first tap leaves it), a touch's tap on
    // the current cell, half off the page's top, starts an edit, whose cell and TextBox, focused in the press with no
    // method, are still brought into view.
    [AvaloniaFact]
    public void A_Touch_On_The_Current_Cell_Half_Off_The_Page_Brings_Its_Edit_Into_View()
    {
        var grid = Grid(20);
        var page = OnAPage(grid);
        using var scene = Show(new StackPanel { Children = { page } });
        Dispatcher.UIThread.RunJobs();
        grid.SelectedIndex = 3;
        grid.CurrentColumn = grid.Columns[0];
        grid.Focus();
        Dispatcher.UIThread.RunJobs();
        page.Offset = new Vector(0, 600 + 30 + 59 * 3 + 30);
        Dispatcher.UIThread.RunJobs();
        var offset = page.Offset.Y;

        var cell = Cells(Row(grid, 3))[0];
        var at = cell.TranslatePoint(new Point(cell.Bounds.Width / 2, cell.Bounds.Height - 10), scene.Window)!.Value;
        var touch = scene.Window.TouchBegin(at);
        Dispatcher.UIThread.RunJobs();
        scene.Window.TouchEnd(touch, at);
        Dispatcher.UIThread.RunJobs();

        Assert.IsType<TextBox>(cell.Content);
        Assert.True(page.Offset.Y < offset, "the edit wasn't brought into view");
    }

    // One tap on a check box cell's box toggles it (#298) and, as no keyboard comes up for it, keeps the page still: with
    // the grid focused (as a first tap leaves it), the box of a row half off the page's top, whose edit DataGrid focuses
    // the cell of from code, isn't brought into view.
    [AvaloniaTheory]
    [InlineData("touch")]
    [InlineData("mouse")]
    public void A_Tap_On_A_Box_Half_Off_The_Page_Toggles_It_And_Leaves_The_Page_Where_It_Is(string pointer)
    {
        var grid = Grid(20, checkBoxes: true);
        var page = OnAPage(grid);
        using var scene = Show(new StackPanel { Children = { page } });
        Dispatcher.UIThread.RunJobs();
        grid.SelectedIndex = 0;
        grid.CurrentColumn = grid.Columns[0];
        grid.Focus();
        Dispatcher.UIThread.RunJobs();
        page.Offset = new Vector(0, 600 + 30 + 59 * 3 + 30);
        Dispatcher.UIThread.RunJobs();
        var offset = page.Offset.Y;

        var box = Assert.IsType<CheckBox>(Cells(Row(grid, 3))[2].Content);
        var at = box.TranslatePoint(new Point(box.Bounds.Width / 2, box.Bounds.Height - 10), scene.Window)!.Value;
        if (pointer == "touch")
        {
            var touch = scene.Window.TouchBegin(at);
            Dispatcher.UIThread.RunJobs();
            scene.Window.TouchEnd(touch, at);
            Dispatcher.UIThread.RunJobs();
        }
        else
        {
            scene.Window.MouseDown(at, Avalonia.Input.MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Release(scene, at);
        }

        Assert.Equal(3, grid.SelectedIndex);
        Assert.True(Assert.IsType<CheckBox>(Cells(Row(grid, 3))[2].Content).IsChecked);
        Assert.Equal(offset, page.Offset.Y);
    }

    // A finger that starts a pan on a box toggles nothing: a touch's box edit waits for its tap, which a pan never is.
    [AvaloniaFact]
    public void A_Pan_That_Starts_On_A_Box_Toggles_Nothing()
    {
        var grid = Grid(20, checkBoxes: true);
        var page = OnAPage(grid);
        using var scene = Show(new StackPanel { Children = { page } });
        Dispatcher.UIThread.RunJobs();
        page.Offset = new Vector(0, 600);
        Dispatcher.UIThread.RunJobs();
        var offset = page.Offset.Y;

        var box = Assert.IsType<CheckBox>(Cells(Row(grid, 1))[2].Content);
        var at = box.TranslatePoint(new Point(box.Bounds.Width / 2, box.Bounds.Height / 2), scene.Window)!.Value;
        var touch = scene.Window.TouchBegin(at);
        Dispatcher.UIThread.RunJobs();
        for (var step = 1; step <= 6; step++)
        {
            scene.Window.TouchMove(touch, at - new Point(0, 10 * step));
            Dispatcher.UIThread.RunJobs();
        }
        scene.Window.TouchEnd(touch, at - new Point(0, 60));
        Dispatcher.UIThread.RunJobs();

        Assert.True(page.Offset.Y > offset, "the page didn't pan");
        Assert.False(Assert.IsType<CheckBox>(Cells(Row(grid, 1))[2].Content).IsChecked);
        Assert.DoesNotContain(":edited", Cells(Row(grid, 1))[2].Classes);
        Assert.False(((List<Item>)grid.ItemsSource!)[1].Done);
    }

    // The press is the pointer's only while it is routed: after a tap, the grid focused again from code is still brought
    // into view.
    [AvaloniaFact]
    public void After_A_Tap_The_Grid_Focused_From_Code_Is_Brought_Into_View()
    {
        var grid = Grid(20);
        var above = new Button { Content = "above" };
        var page = new ScrollViewer { Height = 200, Content = new StackPanel { Children = { above, new Border { Height = 600 }, grid } } };
        using var scene = Show(new StackPanel { Children = { page } });
        Dispatcher.UIThread.RunJobs();
        page.Offset = new Vector(0, 700);
        Dispatcher.UIThread.RunJobs();

        var row = Row(grid, 1);
        var at = row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height / 2), scene.Window)!.Value;
        var touch = scene.Window.TouchBegin(at);
        Dispatcher.UIThread.RunJobs();
        scene.Window.TouchEnd(touch, at);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, grid.SelectedIndex);
        Assert.Equal(700, page.Offset.Y);

        above.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, page.Offset.Y);

        grid.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(page.Offset.Y > 600, "the grid wasn't brought into view");
    }

    // The keyboard's focus still brings the grid into view: Tab from a button above it, off the page, scrolls to it.
    [AvaloniaFact]
    public void Tab_Into_A_Grid_Off_The_Page_Brings_It_Into_View()
    {
        var grid = Grid(20);
        var above = new Button { Content = "above" };
        var page = new ScrollViewer { Height = 200, Content = new StackPanel { Children = { above, new Border { Height = 600 }, grid } } };
        using var scene = Show(new StackPanel { Children = { page } });
        Dispatcher.UIThread.RunJobs();
        above.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, page.Offset.Y);

        scene.Window.KeyPress(Avalonia.Input.Key.Tab, Avalonia.Input.RawInputModifiers.None, Avalonia.Input.PhysicalKey.Tab, null);
        Dispatcher.UIThread.RunJobs();

        Assert.True(grid.IsKeyboardFocusWithin, "Tab didn't reach the grid");
        Assert.True(page.Offset.Y > 600, "the grid wasn't brought into view");
    }

    // Nor the grid's own rows, when it has a height of its own.
    [AvaloniaFact]
    public void A_Selection_Doesnt_Scroll_The_Grids_Own_Rows()
    {
        var grid = Grid(20);
        grid.Height = 200;
        grid.SelectedIndex = 15;
        using var scene = Show(Host(grid));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, Part<ScrollBar>(grid, "PART_VerticalScrollbar").Value);
        Assert.True(Row(grid, 0).IsVisible);
    }

    // A grid with a height of its own keeps its headers while its rows scroll, on Wp81's thin indicator.
    [AvaloniaFact]
    public void A_Tall_Grid_Keeps_Its_Headers_Above_Its_Rows()
    {
        var grid = Grid(20);
        grid.Height = 200;
        using var scene = Show(Host(grid));

        var bar = Part<ScrollBar>(grid, "PART_VerticalScrollbar");
        Assert.True(bar.IsVisible);
        Near(7, bar.Bounds.Width);
        // The bar's column is the bar's: the empty corner header over it has no padding.
        Near(360 - 7, Part<DataGridRowsPresenter>(grid, "PART_RowsPresenter").Bounds.Width);
        Assert.Contains(bar.GetVisualDescendants().OfType<Thumb>(), thumb => thumb.Theme == Resource<ControlTheme>(grid, "Wp81ScrollBarPanningThumbTheme"));

        grid.ScrollIntoView(((List<Item>)grid.ItemsSource!)[15], null);
        Dispatcher.UIThread.RunJobs();
        Assert.True(bar.Value > 0);
        Near(0, Headers(grid)[0].TranslatePoint(default, grid)!.Value.Y);
        Assert.True(Row(grid, 15).TranslatePoint(default, grid)!.Value.Y >= Part<Border>(grid, "PART_HeaderRule").Bounds.Height - 1);
    }

    // A column dragged to a new place shows where it goes as a 1.5 line in the accent.
    [AvaloniaFact]
    public void The_Drop_Line_Is_A_Line_In_The_Accent()
    {
        var grid = Grid();
        var host = new Border();
        using var scene = Show(new StackPanel { Children = { grid, host } });
        var line = Assert.IsType<Rectangle>(grid.DropLocationIndicatorTemplate!.Build());
        host.Child = line;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1.5, line.Width);
        Assert.Same(Resource<IBrush>(grid, "PhoneAccentBrush"), line.Fill);
    }
}
