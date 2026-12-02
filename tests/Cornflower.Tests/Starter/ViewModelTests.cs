using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Cornflower.Controls;
using Cornflower.Starter.Models;
using Cornflower.Starter.Services;
using Cornflower.Starter.ViewModels;

namespace Cornflower.Tests.Starter;

/// <summary>The starter's view models, with a stand-in for the frame.</summary>
public class ViewModelTests
{
    [AvaloniaFact]
    public void The_Main_Page_Splits_The_Tasks_And_Follows_Each_Change()
    {
        using var scope = new StarterScope(tasks: [new TaskItem { Title = "a" }, new TaskItem { Title = "b", IsDone = true }]);
        var model = new MainViewModel(scope.Services, new FakeShell());

        Assert.Equal(["a"], model.ToDo.Select(r => r.Title));
        Assert.Equal(["b"], model.Done.Select(r => r.Title));
        Assert.False(model.HasNothingToDo);

        model.ToDo.Single().ToggleDone();
        Assert.Empty(model.ToDo);
        Assert.True(model.HasNothingToDo);
        Assert.Equal(2, model.Done.Count);
        Assert.Equal("mark as to do", model.Done.First(r => r.Title == "a").ToggleDoneText);
    }

    [AvaloniaFact]
    public void The_App_Bar_Asks_The_Frame_For_Its_Pages_And_Leaves_The_Check_Mode_First()
    {
        using var scope = new StarterScope(tasks: [new TaskItem { Title = "a" }]);
        var shell = new FakeShell();
        var model = new MainViewModel(scope.Services, shell);

        model.Add();
        model.Open(model.ToDo.Single());
        model.Select();
        Assert.True(model.IsSelecting);
        model.OpenSettings();
        Assert.False(model.IsSelecting);
        model.OpenAbout();

        Assert.Equal(["new task", "task a", "settings", "about"], shell.Shown);
    }

    [AvaloniaFact]
    public void Delete_Asks_First_And_Keeps_The_Tasks_If_The_Answer_Is_No()
    {
        using var scope = new StarterScope(tasks: [new TaskItem { Title = "a" }, new TaskItem { Title = "b" }]);
        var shell = new FakeShell { Confirms = false };
        var model = new MainViewModel(scope.Services, shell);
        model.Select();

        Done(model.DeleteAsync(model.ToDo.ToList()));
        Assert.Equal("delete?|These 2 tasks will be deleted.|delete", Assert.Single(shell.Asked));
        Assert.Equal(2, model.ToDo.Count);
        Assert.True(model.IsSelecting);

        shell.Confirms = true;
        Done(model.DeleteAsync(model.ToDo.ToList()));
        Assert.Empty(model.ToDo);
        Assert.False(model.IsSelecting);
    }

    [AvaloniaFact]
    public void With_Ask_Before_Deleting_Off_Delete_Asks_Nothing()
    {
        using var scope = new StarterScope(new AppSettings { ConfirmDelete = false }, [new TaskItem { Title = "a" }]);
        var shell = new FakeShell();
        var model = new MainViewModel(scope.Services, shell);

        Done(model.ToDo.Single().Delete());

        Assert.Empty(shell.Asked);
        Assert.Empty(model.ToDo);
    }

    [AvaloniaFact]
    public void A_New_Task_Needs_A_Title_And_Saves_Trimmed_With_Its_Due_Day()
    {
        using var scope = new StarterScope();
        var shell = new FakeShell();
        var editor = new TaskEditorViewModel(null, scope.Services, shell);
        Assert.True(editor.IsNew);
        Assert.Equal("new task", editor.PageTitle);
        Assert.False(editor.CanSave);

        editor.Save();
        Assert.Empty(scope.Services.Tasks.ToDo);
        Assert.Equal(0, shell.Backs);

        editor.Title = "  buy milk ";
        editor.Notes = "semi-skimmed\n";
        editor.HasDue = true;
        editor.Due = new DateTimeOffset(2026, 12, 24, 18, 30, 0, TimeSpan.FromHours(2));
        Assert.True(editor.CanSave);
        editor.Save();

        var task = Assert.Single(scope.Services.Tasks.ToDo);
        Assert.Equal("buy milk", task.Title);
        Assert.Equal("semi-skimmed", task.Notes);
        Assert.Equal(new DateTime(2026, 12, 24), task.Due!.Value.Date);
        Assert.Equal(TimeSpan.Zero, task.Due.Value.TimeOfDay);
        Assert.Equal(1, shell.Backs);
    }

    [AvaloniaFact]
    public void Save_And_Delete_Work_Once_As_The_Page_Turns_Away()
    {
        using var scope = new StarterScope(new AppSettings { ConfirmDelete = false }, [new TaskItem { Title = "a" }]);
        var shell = new FakeShell();
        var editor = new TaskEditorViewModel(null, scope.Services, shell) { Title = "b" };

        editor.Save();
        editor.Save();
        Assert.Equal(["a", "b"], scope.Services.Tasks.ToDo.Select(t => t.Title).Order());
        Assert.Equal(1, shell.Backs);

        var existing = new TaskEditorViewModel(scope.Services.Tasks.ToDo.Single(t => t.Title == "a"), scope.Services, shell);
        Done(existing.Delete());
        existing.Save();
        Assert.Equal(["b"], scope.Services.Tasks.ToDo.Select(t => t.Title));
        Assert.Equal(2, shell.Backs);
    }

    [AvaloniaFact]
    public void Stopped_The_Main_Page_Follows_No_Change_And_Started_It_Catches_Up()
    {
        using var scope = new StarterScope(tasks: [new TaskItem { Title = "a" }]);
        var model = new MainViewModel(scope.Services, new FakeShell());

        model.Stop();
        scope.Services.Tasks.Save(new TaskItem { Title = "b" });
        Assert.Single(model.ToDo);

        model.Start();
        Assert.Equal(2, model.ToDo.Count);
        model.Start();
        scope.Services.Tasks.Save(new TaskItem { Title = "c" });
        Assert.Equal(3, model.ToDo.Count);
    }

    [AvaloniaFact]
    public void A_Change_To_The_Tasks_Leaves_Nothing_Checked()
    {
        using var scope = new StarterScope(tasks: [new TaskItem { Title = "a" }, new TaskItem { Title = "b" }]);
        var model = new MainViewModel(scope.Services, new FakeShell());
        model.Select();
        model.SelectedCount = 2;

        model.SetDone(model.ToDo[0].Item, true);

        Assert.Equal(0, model.SelectedCount);
        Assert.False(model.CanDelete);
    }

    [AvaloniaFact]
    public void A_Theme_The_App_Doesnt_Know_Shows_As_The_First_Choice()
    {
        using var scope = new StarterScope();
        scope.Services.Settings.Theme = (ThemeChoice)5;

        Assert.Equal(ThemeChoice.Dark, new SettingsViewModel(scope.Services, Application.Current!).SelectedTheme.Choice);
    }

    [AvaloniaFact]
    public void Editing_Changes_The_Task_Only_When_Saved_And_No_Due_Date_Clears_It()
    {
        var task = new TaskItem { Title = "a", Due = DateTimeOffset.Now };
        using var scope = new StarterScope(tasks: [task]);
        var stored = scope.Services.Tasks.ToDo.Single();

        var editor = new TaskEditorViewModel(stored, scope.Services, new FakeShell());
        Assert.Equal("edit task", editor.PageTitle);
        Assert.True(editor.HasDue);
        editor.Title = "b";
        editor.HasDue = false;
        editor.IsDone = true;
        Assert.Equal("a", stored.Title);

        editor.Save();
        Assert.Equal("b", stored.Title);
        Assert.Null(stored.Due);
        Assert.Equal(stored, Assert.Single(scope.Services.Tasks.Done));
    }

    [AvaloniaFact]
    public void Each_Setting_Is_Put_On_The_App_At_Once_And_Saved()
    {
        using var scope = new StarterScope();
        var app = Application.Current!;
        var model = new SettingsViewModel(scope.Services, app);
        Assert.Equal(ThemeVariant.Dark, app.RequestedThemeVariant);
        Assert.Equal(Color.Parse("#FF6495ED"), app.Resources[Accents.AccentKey]);

        model.SelectedTheme = model.Themes.Single(t => t.Choice == ThemeChoice.Light);
        Assert.Equal(ThemeVariant.Light, app.RequestedThemeVariant);
        model.SelectedTheme = model.Themes.Single(t => t.Choice == ThemeChoice.System);
        Assert.Equal(ThemeVariant.Default, app.RequestedThemeVariant);

        model.SelectedAccent = model.Accents.Single(a => a.Name == "Lime");
        Assert.Equal(Color.Parse("#FFA4C400"), app.Resources[Accents.AccentKey]);

        model.Animations = false;
        Assert.False(CornflowerConfig.Animated);

        model.ConfirmDelete = false;

        var saved = scope.Services.Storage.LoadSettings();
        Assert.Equal(ThemeChoice.System, saved.Theme);
        Assert.Equal("Lime", saved.Accent);
        Assert.False(saved.Animations);
        Assert.False(saved.ConfirmDelete);
    }

    [AvaloniaFact]
    public void The_Accents_Are_The_Apps_Own_Then_The_Phones_Twenty_In_Its_Order_With_The_Themes_Colours()
    {
        using var scope = new StarterScope();
        var model = new SettingsViewModel(scope.Services, Application.Current!);

        Assert.Equal(21, model.Accents.Count);
        Assert.Equal("cornflower", model.Accents[0].DisplayName);
        Assert.Equal(Color.Parse("#FF6495ED"), model.Accents[0].Color);
        Assert.Equal("lime", model.Accents[1].DisplayName);
        Assert.Equal("taupe", model.Accents[20].DisplayName);
        Assert.Equal(Color.Parse("#FF3E65FF"), model.Accents.Single(a => a.Name == "Cobalt").Color);
        Assert.Equal("Cornflower", model.SelectedAccent.Name);
        Assert.DoesNotContain(model.Accents, a => a.Color == Colors.Transparent);
    }

    [AvaloniaFact]
    public void Reset_Puts_Every_Setting_Back()
    {
        using var scope = new StarterScope(new AppSettings { Theme = ThemeChoice.Light, Accent = "Red", Animations = false, ConfirmDelete = false });
        var app = Application.Current!;
        Assert.Equal(ThemeVariant.Light, app.RequestedThemeVariant);
        Assert.False(CornflowerConfig.Animated);
        var model = new SettingsViewModel(scope.Services, app);
        var changed = new List<string?>();
        model.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        model.Reset();

        Assert.Equal(ThemeVariant.Dark, app.RequestedThemeVariant);
        Assert.Equal(Color.Parse("#FF6495ED"), app.Resources[Accents.AccentKey]);
        Assert.True(CornflowerConfig.Animated);
        Assert.Equal("Cornflower", scope.Services.Storage.LoadSettings().Accent);
        // Every binding reads its value again.
        Assert.Equal([""], changed);
    }

    [AvaloniaFact]
    public void An_Accent_The_App_Doesnt_Have_Is_Its_Own()
    {
        using var scope = new StarterScope(new AppSettings { Accent = "Chartreuse" });
        var app = Application.Current!;

        Assert.Equal(Color.Parse("#FF6495ED"), app.Resources[Accents.AccentKey]);
        Assert.Equal("Cornflower", new SettingsViewModel(scope.Services, app).SelectedAccent.Name);
    }

    [Fact]
    public void The_About_Page_Shows_The_Version_Without_The_Commit()
    {
        var model = new AboutViewModel();
        // The app's own version, as the Android head's ApplicationDisplayVersion, not the packages'.
        Assert.Equal("1.0", model.Version);
        Assert.Equal("https://github.com/wdcossey/Cornflower", model.Repository.ToString());
    }

    /// <summary>A task that has already finished, as the fake frame's answers are: the scope isn't held across an await.</summary>
    private static void Done(Task task)
    {
        Assert.True(task.IsCompleted);
        task.GetAwaiter().GetResult();
    }
}
