using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Cornflower.Controls;
using Cornflower.Starter;
using Cornflower.Starter.Models;
using Cornflower.Starter.Services;
using Cornflower.Starter.ViewModels;
using Cornflower.Starter.Views;

namespace Cornflower.Tests.Starter;

/// <summary>The starter app headless, as it starts: its pages, its app bars, Back and its settings.</summary>
public class StarterAppTests
{
    private static void Settle(TestClock clock, double ms = 1000)
    {
        clock.At(clock.Now.TotalMilliseconds + ms);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>What a click does: the Click event, then the command .</summary>
    private static void Click(Button button)
    {
        Assert.True(button.IsEffectivelyEnabled);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (button.Command is { } command && command.CanExecute(button.CommandParameter))
            command.Execute(button.CommandParameter);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Tap(Window window, Visual target)
    {
        var at = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Back(Window window)
    {
        window.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static T Current<T>(Shell shell) where T : Page => Assert.IsType<T>(shell.Navigation.CurrentPage);

    private static IEnumerable<ListBoxItem> Items(ListBox list) => list.GetVisualDescendants().OfType<ListBoxItem>();

    [AvaloniaFact]
    public void It_Opens_On_A_Pivot_Titled_With_The_Apps_Name_In_The_Themes_Page()
    {
        using var scope = new StarterScope();
        var shell = scope.Show();

        var page = Current<MainPage>(shell);
        var pivot = page.GetVisualDescendants().OfType<Pivot>().Single();
        Assert.Equal("CORNFLOWER STARTER", pivot.Title);
        Assert.Equal(["to do", "done"], pivot.Items.OfType<PivotItem>().Select(i => i.Header));
        // The theme's page: its own background, dark as the settings ask, and no navigation bar.
        Assert.Equal(Colors.Black, Assert.IsAssignableFrom<ISolidColorBrush>(page.Background).Color);
        Assert.False(NavigationPage.GetHasNavigationBar(page));
        // The page fills the window, so its app bar is at the foot.
        Assert.Equal(new Size(450, 800), page.Bounds.Size);
        var bar = Assert.IsType<CommandBar>(page.BottomCommandBar);
        Assert.Equal(800, bar.TranslatePoint(new Point(0, bar.Bounds.Height), scope.Window)!.Value.Y, 0.01);
    }

    [AvaloniaFact]
    public void With_No_Tasks_The_List_Says_So()
    {
        using var scope = new StarterScope();
        var shell = scope.Show();

        var empty = Current<MainPage>(shell).GetVisualDescendants().OfType<TextBlock>()
            .Single(t => t.Text == "nothing to do. tap add to make a task.");
        Assert.True(empty.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Add_Opens_A_New_Task_And_Save_Brings_It_Back_To_The_List()
    {
        using var scope = new StarterScope();
        using var clock = new TestClock();
        var shell = scope.Show();
        var main = Current<MainPage>(shell);

        Click(main.FindControl<CommandBarButton>("AddButton")!);
        Settle(clock);
        var page = Current<TaskPage>(shell);
        Assert.Equal("new task", page.GetVisualDescendants().OfType<PageHeader>().Single().Title);
        var save = page.FindControl<CommandBarButton>("SaveButton")!;
        Assert.False(save.IsEffectivelyEnabled);
        Assert.False(page.FindControl<CommandBarButton>("DeleteButton")!.IsVisible);
        Assert.False(page.FindControl<DatePicker>("DuePicker")!.IsVisible);

        page.FindControl<TextBox>("TitleBox")!.Text = "water the plants";
        page.FindControl<ToggleSwitch>("DueSwitch")!.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(page.FindControl<DatePicker>("DuePicker")!.IsVisible);
        Assert.True(save.IsEffectivelyEnabled);
        Click(save);
        Settle(clock);

        Assert.Same(main, Current<MainPage>(shell));
        var row = Assert.IsType<TaskRow>(Items(main.FindControl<ListBox>("ToDoList")!).Single().DataContext);
        Assert.Equal("water the plants", row.Title);
        Assert.Equal("due today", row.Detail);
        Assert.Equal("water the plants", scope.Services.Storage.LoadTasks().Single().Title);
    }

    [AvaloniaFact]
    public void A_Tap_On_A_Task_Opens_It_And_Back_Leaves_It_Unchanged()
    {
        using var scope = new StarterScope(tasks: [new TaskItem { Title = "call home" }]);
        using var clock = new TestClock();
        var shell = scope.Show();
        var main = Current<MainPage>(shell);

        Tap(scope.Window, Items(main.FindControl<ListBox>("ToDoList")!).Single());
        Settle(clock);
        var page = Current<TaskPage>(shell);
        Assert.Equal("edit task", page.GetVisualDescendants().OfType<PageHeader>().Single().Title);
        var title = page.FindControl<TextBox>("TitleBox")!;
        Assert.Equal("call home", title.Text);
        Assert.True(page.FindControl<CommandBarButton>("DeleteButton")!.IsVisible);

        title.Text = "call work";
        Back(scope.Window);
        Settle(clock);

        Assert.Same(main, Current<MainPage>(shell));
        Assert.Equal("call home", scope.Services.Tasks.ToDo.Single().Title);
    }

    [AvaloniaFact]
    public void Save_Tapped_While_The_Page_Turns_In_Goes_Back_When_The_Turn_Ends()
    {
        using var scope = new StarterScope(new AppSettings { ConfirmDelete = false }, [new TaskItem { Title = "a" }]);
        using var clock = new TestClock();
        var shell = scope.Show();
        var main = Current<MainPage>(shell);

        Tap(scope.Window, Items(main.FindControl<ListBox>("ToDoList")!).Single());
        Assert.True(shell.Navigation.IsNavigating);
        var page = Current<TaskPage>(shell);
        page.FindControl<TextBox>("TitleBox")!.Text = "b";
        Dispatcher.UIThread.RunJobs();
        Click(page.FindControl<CommandBarButton>("SaveButton")!);
        Settle(clock);

        Assert.Same(main, Current<MainPage>(shell));
        Assert.Equal("b", scope.Services.Tasks.ToDo.Single().Title);
    }

    [AvaloniaFact]
    public void Select_Puts_The_List_In_Its_Check_Mode_And_Locks_The_Pivot_Until_Back()
    {
        using var scope = new StarterScope(new AppSettings { ConfirmDelete = false },
            [new TaskItem { Title = "a" }, new TaskItem { Title = "b" }, new TaskItem { Title = "c" }]);
        var shell = scope.Show();
        var main = Current<MainPage>(shell);
        var list = main.FindControl<ListBox>("ToDoList")!;
        var pivot = main.FindControl<Pivot>("Pivot")!;
        var delete = main.FindControl<CommandBarButton>("DeleteButton")!;

        Assert.False(delete.IsVisible);
        Click(main.FindControl<CommandBarButton>("SelectButton")!);

        Assert.True(pivot.IsLocked);
        Assert.Equal(SelectionMode.Multiple | SelectionMode.Toggle, list.SelectionMode);
        Assert.False(ListBoxOptions.GetIsItemClickEnabled(list));
        Assert.True(delete.IsVisible);
        Assert.False(delete.IsEffectivelyEnabled);
        Assert.False(main.FindControl<CommandBarButton>("AddButton")!.IsVisible);

        // Back leaves the check mode, and stays in the app.
        Back(scope.Window);
        Assert.False(pivot.IsLocked);
        Assert.Equal(SelectionMode.Single, list.SelectionMode);
        Assert.True(ListBoxOptions.GetIsItemClickEnabled(list));
        Assert.Same(main, Current<MainPage>(shell));
    }

    [AvaloniaFact]
    public void In_The_Check_Mode_Taps_Check_Tasks_And_Delete_Deletes_Them()
    {
        using var scope = new StarterScope(new AppSettings { ConfirmDelete = false },
            [new TaskItem { Title = "a" }, new TaskItem { Title = "b" }, new TaskItem { Title = "c" }]);
        var shell = scope.Show();
        var main = Current<MainPage>(shell);
        var list = main.FindControl<ListBox>("ToDoList")!;
        Click(main.FindControl<CommandBarButton>("SelectButton")!);

        var items = Items(list).ToList();
        Tap(scope.Window, items[0]);
        Tap(scope.Window, items[2]);
        Assert.Equal(2, list.SelectedItems!.Count);
        var delete = main.FindControl<CommandBarButton>("DeleteButton")!;
        Assert.True(delete.IsEffectivelyEnabled);
        // Tapping a task in the check mode opens nothing.
        Assert.Same(main, Current<MainPage>(shell));

        Click(delete);

        Assert.Equal(["b"], scope.Services.Tasks.ToDo.Select(t => t.Title));
        Assert.False(main.FindControl<Pivot>("Pivot")!.IsLocked);
        Assert.Equal(SelectionMode.Single, list.SelectionMode);
    }

    [AvaloniaFact]
    public void The_App_Bars_Menu_Opens_Settings_And_About()
    {
        using var scope = new StarterScope();
        using var clock = new TestClock();
        var shell = scope.Show();
        var main = Current<MainPage>(shell);
        var bar = Assert.IsType<CommandBar>(main.BottomCommandBar);

        bar.IsOpen = true;
        Settle(clock);
        Click(main.FindControl<CommandBarButton>("SettingsButton")!);
        Settle(clock);
        Assert.Equal("settings", Current<SettingsPage>(shell).GetVisualDescendants().OfType<PageHeader>().Single().Title);
        Back(scope.Window);
        Settle(clock);

        bar.IsOpen = true;
        Settle(clock);
        Click(main.FindControl<CommandBarButton>("AboutButton")!);
        Settle(clock);
        var about = Current<AboutPage>(shell);
        Assert.StartsWith("version ", about.FindControl<TextBlock>("VersionText")!.Text);
        Assert.NotNull(about.FindControl<HyperlinkButton>("RepositoryLink")!.NavigateUri);
    }

    [AvaloniaFact]
    public void The_Settings_Page_Shows_The_Settings_And_Its_Choices_Change_The_App()
    {
        using var scope = new StarterScope();
        using var clock = new TestClock();
        var shell = scope.Show();
        shell.ShowSettings();
        Settle(clock);
        var page = Current<SettingsPage>(shell);
        var themeBox = page.FindControl<ComboBox>("ThemeBox")!;
        var accentBox = page.FindControl<ComboBox>("AccentBox")!;

        Assert.Equal("dark", Assert.IsType<ThemeOption>(themeBox.SelectedItem).Name);
        Assert.Equal(21, accentBox.ItemCount);
        Assert.Equal("cornflower", Assert.IsType<AccentOption>(accentBox.SelectedItem).DisplayName);
        Assert.True(page.FindControl<ToggleSwitch>("AnimationsSwitch")!.IsChecked);
        Assert.True(page.FindControl<ToggleSwitch>("ConfirmSwitch")!.IsChecked);

        // The page's own accent brush follows the accent picked.
        var accent = new Border();
        accent[!Border.BackgroundProperty] = new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("PhoneAccentBrush");
        page.FindControl<StackPanel>("SettingsPanel")!.Children.Add(accent);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Color.Parse("#FF6495ED"), Assert.IsAssignableFrom<ISolidColorBrush>(accent.Background).Color);
        accentBox.SelectedItem = ((IEnumerable<AccentOption>)accentBox.ItemsSource!).Single(a => a.Name == "Emerald");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Color.Parse("#FF008A00"), Assert.IsAssignableFrom<ISolidColorBrush>(accent.Background).Color);

        themeBox.SelectedItem = ((IEnumerable<ThemeOption>)themeBox.ItemsSource!).Single(t => t.Choice == ThemeChoice.Light);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(ThemeVariant.Light, page.ActualThemeVariant);
        Assert.Equal(Colors.White, Assert.IsAssignableFrom<ISolidColorBrush>(page.Background).Color);

        page.FindControl<ToggleSwitch>("AnimationsSwitch")!.IsChecked = false;
        Assert.False(CornflowerConfig.Animated);

        var saved = scope.Services.Storage.LoadSettings();
        Assert.Equal("Emerald", saved.Accent);
        Assert.Equal(ThemeChoice.Light, saved.Theme);
        Assert.False(saved.Animations);
    }

    [AvaloniaFact]
    public void The_Accent_ComboBox_Opens_The_Full_Screen_Picker_And_The_Theme_ComboBox_Opens_In_Place()
    {
        using var scope = new StarterScope();
        using var clock = new TestClock();
        var shell = scope.Show();
        shell.ShowSettings();
        Settle(clock);
        var page = Current<SettingsPage>(shell);

        // The phone's rule, by the count: five items or fewer open in place, six or more the full-screen list.
        var accentBox = page.FindControl<ComboBox>("AccentBox")!;
        accentBox.IsDropDownOpen = true;
        Settle(clock);
        Assert.Contains(scope.Window.GetVisualDescendants().OfType<ListPickerFlyoutPresenter>(), p => p.IsEffectivelyVisible);
        Back(scope.Window);
        Settle(clock);
        Assert.False(accentBox.IsDropDownOpen);

        var themeBox = page.FindControl<ComboBox>("ThemeBox")!;
        themeBox.IsDropDownOpen = true;
        Settle(clock);
        Assert.DoesNotContain(scope.Window.GetVisualDescendants().OfType<ListPickerFlyoutPresenter>(), p => p.IsEffectivelyVisible);
        Assert.Same(page, Current<SettingsPage>(shell));
    }

    [AvaloniaFact]
    public void The_App_Starts_With_The_Saved_Settings()
    {
        using var scope = new StarterScope(new AppSettings { Theme = ThemeChoice.Light, Accent = "Magenta" });
        var shell = scope.Show();

        var page = Current<MainPage>(shell);
        Assert.Equal(ThemeVariant.Light, page.ActualThemeVariant);
        Assert.Equal(Color.Parse("#FFD80073"), Application.Current!.Resources[Accents.AccentKey]);
    }

    [AvaloniaFact]
    public void On_Desktop_Esc_Is_Back()
    {
        using var scope = new StarterScope();
        using var clock = new TestClock();
        var shell = new Shell(scope.Services);
        var window = new MainWindow { Content = shell.Root };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            shell.ShowAbout();
            Settle(clock);
            Current<AboutPage>(shell);

            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Dispatcher.UIThread.RunJobs();
            Settle(clock);

            Current<MainPage>(shell);
        }
        finally
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
    }
}
