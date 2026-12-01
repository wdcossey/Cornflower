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
using Cornflower.Controls;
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

    // A tap on the current row's check box toggles it once, as a press does (DataGridCheckBoxColumn's rule). Its row
    // tilts, as for any press: only an edit in a text box puts the row at rest (#297).
    [AvaloniaFact]
    public void A_Tap_On_The_Current_Check_Box_Toggles_It_Once()
    {
        var grid = Grid();
        using var scene = new Scene(grid, themes: Themes);
        Current(grid, 1, 1);

        var at = Centre(scene, Cell(grid, 1, 1));
        var touch = TouchDown(scene, at);
        Assert.NotEqual(TiltState.Rest, Tilt.Current(grid.GetVisualDescendants().OfType<DataGridRow>().Single(r => r.IsVisible && r.Index == 1)));
        TouchUp(scene, touch, at);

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
        var (scene, nav, page) = OnASecondPage(grid);
        using var _ = scene;
        // Turned off once the themes are made: PlainCellEdit's Back handler, a class handler, is added as its type is
        // first used, and run after Wp81's (the keyboard pan's), which the themes add first. Used before any Wp81Theme
        // was made, it ran first for the rest of the test process, and a later test's Back from a focused TextBox
        // in a grid was the grid's, not the keyboard pan's.
        PlainCellEdit.SetIsEnabled(grid, false);
        Assert.False(PlainCellEdit.GetIsEnabled(grid));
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

    // #297: a tap that edits a cell low on the page, the keyboard coming up as the phone's does while the press's tilt
    // would still be showing (its hold is 182.6 ms). The page moves until the box's caret line clears the keyboard's
    // top, as for a page's own TextBox (#200), and it stays there: the row an edit starts in is put at rest at once,
    // so the pan doesn't read the box's place through a tilt that then eases back and takes the box down under the
    // keyboard (6.1 below its top here with the tilt).
    [AvaloniaFact]
    public void A_Tap_That_Edits_A_Cell_Under_The_Keyboard_Leaves_Its_Caret_Line_Above_It()
    {
        var keyboardOf = PhoneSuggestionList.KeyboardOf;
        var keyboard = new AutoSuggestBoxTests.FakeKeyboard();
        using var config = new ConfigScope();
        CornflowerConfig.KeyboardPanSlide = TimeSpan.Zero;
        using var clock = new TestClock();
        PhoneSuggestionList.KeyboardOf = keyboard.For;
        try
        {
            var grid = Grid();
            using var scene = new Scene(new StackPanel { Children = { new Border { Height = 560 }, grid } }, themes: Themes);
            Current(grid, 1, 0);
            var root = Cell(grid, 1, 0).GetVisualAncestors().OfType<Avalonia.Controls.Primitives.DataGridFrozenGrid>().First(part => part.Name == "PART_Root");
            Assert.True(Cell(grid, 1, 0).TranslatePoint(default, scene.Window)!.Value.Y > AutoSuggestBoxReadings.Keyboard.Top,
                "the cell isn't under the keyboard");

            var at = Centre(scene, Cell(grid, 1, 0));
            TouchUp(scene, TouchDown(scene, at), at);
            var box = Assert.IsType<TextBox>(Cell(grid, 1, 0).Content);
            Assert.Same(box, Focused(scene));
            Assert.Null(root.RenderTransform);
            clock.At(100);
            keyboard.Show(AutoSuggestBoxReadings.Keyboard);
            Dispatcher.UIThread.RunJobs();
            clock.At(1000);
            Dispatcher.UIThread.RunJobs();

            Assert.Null(root.RenderTransform);
            Assert.Equal(AutoSuggestBoxReadings.Keyboard.Top, Behaviours.KeyboardPanTests.CaretBottomIn(box, scene.Window), 0.01);
        }
        finally
        {
            PhoneSuggestionList.KeyboardOf = keyboardOf;
        }
    }

    // The row is put at rest for the edit, not for good: the next press on it, in a cell that starts no edit, tilts it.
    [AvaloniaFact]
    public void The_Row_An_Edit_Started_In_Tilts_Again_At_The_Next_Press()
    {
        var grid = Grid(new DataGridTextColumn { Header = "artist", Width = new DataGridLength(90), Binding = new Binding(nameof(Item.Name)), IsReadOnly = true });
        using var scene = new Scene(grid, themes: Themes);
        Current(grid, 1, 0);
        var at = Centre(scene, Cell(grid, 1, 0));
        TouchUp(scene, TouchDown(scene, at), at);
        Assert.IsType<TextBox>(Cell(grid, 1, 0).Content);
        Assert.True(grid.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true));
        Dispatcher.UIThread.RunJobs();

        var row = grid.GetVisualDescendants().OfType<DataGridRow>().Single(r => r.IsVisible && r.Index == 1);
        Assert.Equal(TiltState.Rest, Tilt.Current(row));
        var on = Centre(scene, Cell(grid, 1, 1));
        var touch = TouchDown(scene, on);
        Assert.IsNotType<TextBox>(Cell(grid, 1, 1).Content);
        Assert.NotEqual(TiltState.Rest, Tilt.Current(row));
        TouchUp(scene, touch, on);
    }

    // #298, the maintainer's decision: on a phone, one tap on a check box cell's box toggles it, in any row, current or
    // not, where DataGrid's own two steps first make the cell current and toggle only at the next tap.

    private static CheckBox Box(DataGrid grid, int row) => Assert.IsType<CheckBox>(Cell(grid, row, 1).Content);

    private static void Tap(Scene scene, Point at, string pointer)
    {
        if (pointer == "touch")
        {
            TouchUp(scene, TouchDown(scene, at), at);
            return;
        }
        scene.Window.MouseDown(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        scene.Window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    // In the check box cell, left of the box: the cell's, not the CheckBox's.
    private static Point Beside(Scene scene, DataGrid grid, int row)
    {
        var cell = Cell(grid, row, 1);
        var at = cell.TranslatePoint(new Point(1, cell.Bounds.Height / 2), scene.Window)!.Value;
        var box = Box(grid, row);
        Assert.False(new Rect(box.Bounds.Size).Contains(scene.Window.TranslatePoint(at, box)!.Value));
        return at;
    }

    // One tap on the box of a row that isn't current selects the row and toggles the box once; the value reaches the
    // item as the edit ends (here, a tap on another row), as any check box edit of DataGrid's.
    [AvaloniaTheory]
    [InlineData("touch")]
    [InlineData("mouse")]
    public void One_Tap_On_The_Box_Of_A_Row_That_Isnt_Current_Toggles_It_And_Selects_The_Row(string pointer)
    {
        var grid = Grid();
        using var scene = new Scene(grid, themes: Themes);
        Current(grid, 0, 0);

        Tap(scene, Centre(scene, Box(grid, 2)), pointer);

        Assert.Equal(2, grid.SelectedIndex);
        Assert.Same(grid.Columns[1], grid.CurrentColumn);
        Assert.True(Box(grid, 2).IsChecked);
        Assert.Contains(":edited", Cell(grid, 2, 1).Classes);
        Tap(scene, Centre(scene, Cell(grid, 0, 0)), pointer);
        Assert.Equal(0, grid.SelectedIndex);
        Assert.DoesNotContain(":edited", Cell(grid, 2, 1).Classes);
        Assert.Equal([false, false, true], Items(grid).Select(item => item.Liked));
    }

    // A second tap on the box toggles it back, and the item keeps what it was.
    [AvaloniaTheory]
    [InlineData("touch")]
    [InlineData("mouse")]
    public void A_Second_Tap_On_The_Box_Toggles_It_Back(string pointer)
    {
        var grid = Grid();
        using var scene = new Scene(grid, themes: Themes);
        Current(grid, 0, 0);

        Tap(scene, Centre(scene, Box(grid, 2)), pointer);
        Assert.True(Box(grid, 2).IsChecked);
        Tap(scene, Centre(scene, Box(grid, 2)), pointer);

        Assert.False(Box(grid, 2).IsChecked);
        Assert.True(grid.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true));
        Dispatcher.UIThread.RunJobs();
        Assert.False(Items(grid)[2].Liked);
    }

    // A tap beside the box, in its cell, keeps DataGrid's two steps: the first selects the row and makes the cell
    // current, the second starts the cell's edit, and neither toggles.
    [AvaloniaTheory]
    [InlineData("touch")]
    [InlineData("mouse")]
    public void A_Tap_Beside_The_Box_Selects_The_Row_And_Toggles_Nothing(string pointer)
    {
        var grid = Grid();
        using var scene = new Scene(grid, themes: Themes);
        Current(grid, 0, 0);

        Tap(scene, Beside(scene, grid, 2), pointer);
        Assert.Equal(2, grid.SelectedIndex);
        Assert.Contains(":current", Cell(grid, 2, 1).Classes);
        Assert.DoesNotContain(":edited", Cell(grid, 2, 1).Classes);
        Assert.False(Box(grid, 2).IsChecked);

        Tap(scene, Beside(scene, grid, 2), pointer);
        Assert.Contains(":edited", Cell(grid, 2, 1).Classes);
        Assert.False(Box(grid, 2).IsChecked);
        Assert.True(grid.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true));
        Dispatcher.UIThread.RunJobs();
        Assert.False(Items(grid)[2].Liked);
    }

    // A right click on the box, which DataGrid makes the cell current with too, toggles nothing.
    [AvaloniaFact]
    public void A_Right_Click_On_The_Box_Toggles_Nothing()
    {
        var grid = Grid();
        using var scene = new Scene(grid, themes: Themes);
        Current(grid, 0, 0);

        var at = Centre(scene, Box(grid, 2));
        scene.Window.MouseDown(at, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();
        scene.Window.MouseUp(at, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();

        Assert.Contains(":current", Cell(grid, 2, 1).Classes);
        Assert.DoesNotContain(":edited", Cell(grid, 2, 1).Classes);
        Assert.False(Box(grid, 2).IsChecked);
    }

    // A press the app handles before the grid sees it changes nothing, on a current cell too (DataGrid starts no edit).
    [AvaloniaFact]
    public void A_Press_The_App_Handles_First_Toggles_Nothing()
    {
        var grid = Grid();
        using var scene = new Scene(grid, themes: Themes);
        Current(grid, 2, 1);
        grid.AddHandler(InputElement.PointerPressedEvent, (_, e) => e.Handled = true, RoutingStrategies.Tunnel);

        Tap(scene, Centre(scene, Box(grid, 2)), "touch");

        Assert.DoesNotContain(":edited", Cell(grid, 2, 1).Classes);
        Assert.False(Box(grid, 2).IsChecked);
    }

    // A tap on the current cell's box is DataGrid's own: the edit begins once, and an app that cancels it sees it once.
    [AvaloniaFact]
    public void A_Tap_On_The_Current_Cells_Box_Begins_The_Edit_Once()
    {
        var grid = Grid();
        var beginnings = 0;
        grid.BeginningEdit += (_, e) =>
        {
            beginnings++;
            e.Cancel = true;
        };
        using var scene = new Scene(grid, themes: Themes);
        Current(grid, 2, 1);

        Tap(scene, Centre(scene, Box(grid, 2)), "touch");

        Assert.Equal(1, beginnings);
        Assert.False(Box(grid, 2).IsChecked);
    }

    // A press the app handles in CellPointerPressed, which DataGrid makes no cell current with, starts no edit anywhere,
    // the current cell's included.
    [AvaloniaFact]
    public void A_Press_The_App_Handles_In_CellPointerPressed_Starts_No_Edit()
    {
        var grid = Grid();
        grid.CellPointerPressed += (_, e) => e.PointerPressedEventArgs.Handled = true;
        using var scene = new Scene(grid, themes: Themes);
        Current(grid, 0, 1);

        Tap(scene, Centre(scene, Box(grid, 2)), "touch");

        Assert.Equal(0, grid.SelectedIndex);
        Assert.DoesNotContain(grid.GetVisualDescendants().OfType<DataGridCell>(), cell => cell.Classes.Contains(":edited"));
        Assert.False(Box(grid, 2).IsChecked);
    }

    // Only a check box column's: a template column whose cell shows a CheckBox keeps DataGrid's two steps.
    [AvaloniaFact]
    public void A_Template_Columns_CheckBox_Keeps_DataGrids_Two_Steps()
    {
        var grid = Grid(new DataGridTemplateColumn
        {
            Header = "liked",
            Width = new DataGridLength(90),
            CellTemplate = new FuncDataTemplate<Item>((_, _) => new CheckBox { MinWidth = 0, IsHitTestVisible = false, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center }),
            CellEditingTemplate = new FuncDataTemplate<Item>((_, _) => new CheckBox { MinWidth = 0 }),
        });
        using var scene = new Scene(grid, themes: Themes);
        Current(grid, 0, 0);

        Tap(scene, Centre(scene, Box(grid, 2)), "touch");

        Assert.Equal(2, grid.SelectedIndex);
        Assert.DoesNotContain(":edited", Cell(grid, 2, 1).Classes);
    }

    // A Ctrl or Shift click on a box builds a selection, as DataGrid's: the row joins it, and the box keeps its value.
    [AvaloniaTheory]
    [InlineData(RawInputModifiers.Control)]
    [InlineData(RawInputModifiers.Shift)]
    public void A_Ctrl_Or_Shift_Click_On_A_Box_Selects_And_Toggles_Nothing(RawInputModifiers modifier)
    {
        var grid = Grid();
        grid.SelectionMode = DataGridSelectionMode.Extended;
        using var scene = new Scene(grid, themes: Themes);
        Current(grid, 0, 0);

        var at = Centre(scene, Box(grid, 2));
        scene.Window.MouseDown(at, MouseButton.Left, modifier);
        Dispatcher.UIThread.RunJobs();
        scene.Window.MouseUp(at, MouseButton.Left, modifier);
        Dispatcher.UIThread.RunJobs();

        Assert.Contains(Items(grid)[2], grid.SelectedItems.Cast<Item>());
        Assert.DoesNotContain(":edited", Cell(grid, 2, 1).Classes);
        Assert.False(Box(grid, 2).IsChecked);
    }

    // In a grid that is no tab stop, which a press doesn't focus, the box's edit still takes the focus, as DataGrid's
    // own press edit does, not a box elsewhere on the page.
    [AvaloniaFact]
    public void In_A_Grid_That_Is_No_Tab_Stop_The_Boxs_Edit_Takes_The_Focus()
    {
        var grid = Grid();
        grid.IsTabStop = false;
        var other = new TextBox();
        using var scene = new Scene(new StackPanel { Children = { other, grid } }, themes: Themes);
        Current(grid, 0, 0);
        other.Focus();
        Dispatcher.UIThread.RunJobs();

        Tap(scene, Centre(scene, Box(grid, 2)), "touch");

        Assert.True(Box(grid, 2).IsChecked);
        Assert.True(Cell(grid, 2, 1).IsKeyboardFocusWithin);
    }
}
