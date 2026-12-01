using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Themes.Simple;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Cornflower.Themes.Wp81;
using Cornflower.Themes.Wp81.DataGrid;

namespace Cornflower.Tests.Controls;

/// <summary>
/// The plain DataGrid's edit on a phone (#290): a touch tap on the current cell starts the edit with its TextBox
/// focused after the release, so the platform's keyboard comes up (Android shows it for the focused element's text input
/// client, and hid it as the release took the focus back to the cell); and Back while a cell is edited ends the edit
/// and stays on the page. The plain theme's rules (ADR 0007): the phone had no grid, so nothing here is measured.
/// </summary>
public class DataGridEditTests
{
    public sealed class Item(string name, bool liked = false)
    {
        public string Name { get; set; } = name;
        public bool Liked { get; set; } = liked;
    }

    private static IStyle[] Themes => [new SimpleTheme(), new Wp81Theme(), new Wp81DataGridTheme()];

    private static DataGrid Grid(DataGridColumn? last = null)
    {
        var grid = new DataGrid
        {
            Width = 360,
            Columns =
            {
                new DataGridTextColumn { Header = "name", Width = new DataGridLength(1, DataGridLengthUnitType.Star), Binding = new Binding(nameof(Item.Name)) },
            },
            ItemsSource = Enumerable.Range(0, 3).Select(i => new Item("song " + i)).ToList(),
        };
        grid.Columns.Add(last ?? new DataGridCheckBoxColumn { Header = "liked", Width = new DataGridLength(90), Binding = new Binding(nameof(Item.Liked)) });
        return grid;
    }

    private static List<Item> Items(DataGrid grid) => (List<Item>)grid.ItemsSource!;

    private static DataGridCell Cell(DataGrid grid, int row, int column) =>
        grid.GetVisualDescendants().OfType<DataGridRow>().Single(r => r.IsVisible && r.Index == row)
            .GetVisualDescendants().OfType<DataGridCell>().Where(cell => cell.Content is not null).ToArray()[column];

    private static Point Centre(Scene scene, Visual control) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), scene.Window)!.Value;

    private static IInputElement? Focused(Scene scene) => scene.Window.FocusManager?.GetFocusedElement();

    // What Avalonia's text input manager asks the focused element for, and gives the platform's keyboard (on Android,
    // AndroidInputMethod.SetClient shows the keyboard for a client and hides it for none).
    private static TextInputMethodClient? ClientOf(IInputElement? focused)
    {
        if (focused is not InputElement element || !InputMethod.GetIsInputMethodEnabled(element))
            return null;
        var query = new TextInputMethodClientRequestedEventArgs { RoutedEvent = InputElement.TextInputMethodClientRequestedEvent };
        element.RaiseEvent(query);
        return query.Client;
    }

    private static void Current(DataGrid grid, int row, int column)
    {
        grid.SelectedIndex = row;
        grid.CurrentColumn = grid.Columns[column];
        Dispatcher.UIThread.RunJobs();
    }

    private static IHeadlessTouchPointer TouchDown(Scene scene, Point at)
    {
        var touch = scene.Window.TouchBegin(at);
        Dispatcher.UIThread.RunJobs();
        return touch;
    }

    private static void TouchUp(Scene scene, IHeadlessTouchPointer touch, Point at)
    {
        scene.Window.TouchEnd(touch, at);
        Dispatcher.UIThread.RunJobs();
    }

    // A tap on the current cell starts the edit as it comes down (DataGrid's rule), and its TextBox, which DataGrid
    // focuses from code, still has the focus once the finger is up, so the keyboard's client is the box's.
    [AvaloniaFact]
    public void A_Tap_On_The_Current_Cell_Edits_It_In_A_Focused_TextBox()
    {
        var grid = Grid();
        using var scene = new Scene(grid, themes: Themes);
        Current(grid, 1, 0);

        var at = Centre(scene, Cell(grid, 1, 0));
        var touch = TouchDown(scene, at);
        var box = Assert.IsType<TextBox>(Cell(grid, 1, 0).Content);
        Assert.Same(box, Focused(scene));
        TouchUp(scene, touch, at);

        Assert.Same(box, Cell(grid, 1, 0).Content);
        Assert.Same(box, Focused(scene));
        Assert.NotNull(ClientOf(Focused(scene)));
        // Typed text commits as the edit ends, as before.
        box.Text = "renamed";
        Assert.True(grid.CommitEdit());
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("renamed", Items(grid)[1].Name);
    }

    // A tap on the current row's check box toggles it once, as a press does (DataGridCheckBoxColumn's rule).
    [AvaloniaFact]
    public void A_Tap_On_The_Current_Check_Box_Toggles_It_Once()
    {
        var grid = Grid();
        using var scene = new Scene(grid, themes: Themes);
        Current(grid, 1, 1);

        var at = Centre(scene, Cell(grid, 1, 1));
        TouchUp(scene, TouchDown(scene, at), at);

        var box = Assert.IsType<CheckBox>(Cell(grid, 1, 1).Content);
        Assert.True(box.IsChecked);
        Assert.Same(box, Focused(scene));
        Assert.True(grid.CommitEdit());
        Assert.True(Items(grid)[1].Liked);
    }

    private static (Scene Scene, NavigationPage Nav, ContentPage Page) OnASecondPage(DataGrid grid)
    {
        var first = new ContentPage();
        var page = new ContentPage();
        var nav = new NavigationPage();
        var scene = new Scene(new PageNavigationHost { Page = nav }, themes: Themes);
        _ = nav.PushAsync(first);
        _ = nav.PushAsync(page, null);
        Dispatcher.UIThread.RunJobs();
        page.Content = grid;
        Dispatcher.UIThread.RunJobs();
        return (scene, nav, page);
    }

    private static RoutedEventArgs Back(Scene scene)
    {
        var request = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        scene.Window.RaiseEvent(request);
        Dispatcher.UIThread.RunJobs();
        return request;
    }

    // Back with the keyboard up, the edit's box focused by the tap: Wp81's keyboard pan takes the box's focus and Back,
    // as on any page (the phone's first Back), DataGrid commits the edit as the focus leaves, and the page stays.
    [AvaloniaFact]
    public void Back_After_A_Tap_Starts_An_Edit_Takes_The_Focus_And_Stays_On_The_Page()
    {
        var grid = Grid();
        var (scene, nav, page) = OnASecondPage(grid);
        using var _ = scene;
        Current(grid, 1, 0);
        var at = Centre(scene, Cell(grid, 1, 0));
        TouchUp(scene, TouchDown(scene, at), at);
        Assert.IsType<TextBox>(Cell(grid, 1, 0).Content).Text = "renamed";

        Assert.True(Back(scene).Handled);

        Assert.Same(page, nav.CurrentPage);
        Assert.Null(ClientOf(Focused(scene)));
        Assert.IsType<TextBlock>(Cell(grid, 1, 0).Content);
        Assert.Equal("renamed", Items(grid)[1].Name);
    }

    // Back while a cell is edited with the focus elsewhere in the grid (here a template column's editing element, which
    // takes no focus) ends the edit, committed, and is taken; the next Back is the page's.
    [AvaloniaFact]
    public void Back_While_A_Cell_Is_Edited_Ends_The_Edit_And_Stays_On_The_Page()
    {
        var grid = Grid(new DataGridTemplateColumn
        {
            Header = "note",
            Width = new DataGridLength(90),
            CellTemplate = new FuncDataTemplate<Item>((_, _) => new TextBlock { Text = "note" }),
            CellEditingTemplate = new FuncDataTemplate<Item>((_, _) => new Border { Child = new TextBlock { Text = "editing" } }),
        });
        var ended = new List<DataGridEditAction>();
        grid.CellEditEnded += (_, e) => ended.Add(e.EditAction);
        var (scene, nav, page) = OnASecondPage(grid);
        using var _ = scene;
        Current(grid, 1, 1);
        grid.Focus();
        Assert.True(grid.BeginEdit());
        Dispatcher.UIThread.RunJobs();
        Assert.Contains(":edited", Cell(grid, 1, 1).Classes);
        Assert.False(Focused(scene) is TextBox);

        Assert.True(Back(scene).Handled);
        Assert.Same(page, nav.CurrentPage);
        Assert.Equal([DataGridEditAction.Commit], ended);
        Assert.DoesNotContain(":edited", Cell(grid, 1, 1).Classes);

        Assert.True(Back(scene).Handled);
        Assert.NotSame(page, nav.CurrentPage);
    }

    // With no edit in progress, Back in the grid is the page's.
    [AvaloniaFact]
    public void Back_With_No_Edit_Is_The_Pages()
    {
        var grid = Grid();
        var (scene, nav, page) = OnASecondPage(grid);
        using var _ = scene;
        Current(grid, 1, 0);
        grid.Focus();
        Dispatcher.UIThread.RunJobs();

        Back(scene);
        Assert.NotSame(page, nav.CurrentPage);
    }

    // A grid the plain theme's behaviour is turned off on leaves Back to the page, edit or not.
    [AvaloniaFact]
    public void Back_In_A_Grid_Without_The_Behaviour_Is_The_Pages()
    {
        var grid = Grid();
        PlainCellEdit.SetIsEnabled(grid, false);
        var (scene, nav, page) = OnASecondPage(grid);
        using var _ = scene;
        Current(grid, 1, 1);
        grid.Focus();
        Assert.True(grid.BeginEdit());
        Dispatcher.UIThread.RunJobs();
        Assert.Contains(":edited", Cell(grid, 1, 1).Classes);

        Back(scene);
        Assert.NotSame(page, nav.CurrentPage);
    }

    private static DataGridTemplateColumn TemplateColumn(Func<Control> editor) => new()
    {
        Header = "note",
        Width = new DataGridLength(90),
        CellTemplate = new FuncDataTemplate<Item>((_, _) => new TextBlock { Text = "note" }),
        CellEditingTemplate = new FuncDataTemplate<Item>((_, _) => editor()),
    };

    // Back while a template column's TextBox has the focus: Wp81's keyboard pan takes the focus and Back, and the edit,
    // which DataGrid leaves open for a template column as the focus goes, is committed; the next Back is the page's.
    [AvaloniaFact]
    public void Back_From_A_Template_Columns_TextBox_Ends_The_Edit()
    {
        var grid = Grid(TemplateColumn(() => new TextBox { Text = "editing" }));
        var ended = new List<DataGridEditAction>();
        grid.CellEditEnded += (_, e) => ended.Add(e.EditAction);
        var (scene, nav, page) = OnASecondPage(grid);
        using var _ = scene;
        Current(grid, 1, 1);
        grid.Focus();
        Assert.True(grid.BeginEdit());
        Dispatcher.UIThread.RunJobs();
        var box = Cell(grid, 1, 1).GetVisualDescendants().OfType<TextBox>().Single();
        box.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.Same(box, Focused(scene));

        Assert.True(Back(scene).Handled);
        Assert.Same(page, nav.CurrentPage);
        Assert.Null(Focused(scene));
        Assert.Equal([DataGridEditAction.Commit], ended);
        Assert.DoesNotContain(":edited", Cell(grid, 1, 1).Classes);

        Back(scene);
        Assert.NotSame(page, nav.CurrentPage);
    }

    // An edit the app won't let commit (its CellEditEnding cancels a commit) is cancelled by Back, which is taken: Back
    // still ends the edit, and the next Back is the page's.
    [AvaloniaFact]
    public void Back_Cancels_An_Edit_That_Wont_Commit()
    {
        var grid = Grid(TemplateColumn(() => new Border { Child = new TextBlock { Text = "editing" } }));
        grid.CellEditEnding += (_, e) => e.Cancel = e.EditAction == DataGridEditAction.Commit;
        var (scene, nav, page) = OnASecondPage(grid);
        using var _ = scene;
        Current(grid, 1, 1);
        grid.Focus();
        Assert.True(grid.BeginEdit());
        Dispatcher.UIThread.RunJobs();

        Assert.True(Back(scene).Handled);
        Assert.Same(page, nav.CurrentPage);
        Assert.DoesNotContain(":edited", Cell(grid, 1, 1).Classes);

        Back(scene);
        Assert.NotSame(page, nav.CurrentPage);
    }

    // A grid in another's row details editing doesn't make the outer grid take Back.
    [AvaloniaFact]
    public void An_Inner_Grids_Edit_Isnt_The_Outer_Grids()
    {
        var grid = Grid();
        grid.RowDetailsVisibilityMode = DataGridRowDetailsVisibilityMode.Visible;
        // The inner edit in a template column whose editor takes no focus, so the outer grid's focus doesn't end it.
        grid.RowDetailsTemplate = new FuncDataTemplate<Item>((_, _) =>
            Grid(TemplateColumn(() => new Border { Child = new TextBlock { Text = "editing" } })));
        var (scene, nav, page) = OnASecondPage(grid);
        using var _ = scene;
        var inner = grid.GetVisualDescendants().OfType<DataGrid>().First();
        Current(inner, 1, 1);
        Assert.True(inner.BeginEdit());
        Dispatcher.UIThread.RunJobs();
        grid.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.Same(grid, Focused(scene));
        Assert.Contains(":edited", Cell(inner, 1, 1).Classes);

        Back(scene);
        Assert.NotSame(page, nav.CurrentPage);
    }
}
