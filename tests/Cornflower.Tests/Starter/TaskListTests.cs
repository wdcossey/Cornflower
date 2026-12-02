using Cornflower.Starter.Models;
using Cornflower.Starter.Services;
using Cornflower.Starter.ViewModels;

namespace Cornflower.Tests.Starter;

/// <summary>The starter's tasks: their order, what each change saves, and each line's second line.</summary>
public sealed class TaskListTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "cornflower-tasks-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private static DateTimeOffset Day(int day) => new(2026, 12, day, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void To_Do_Is_Soonest_Due_First_Then_Undated_Newest_First_And_Done_Newest_First()
    {
        var list = new TaskList(new Storage(_folder));
        list.Save(new TaskItem { Title = "undated old", Created = Day(1) });
        list.Save(new TaskItem { Title = "due 20", Due = Day(20), Created = Day(2) });
        list.Save(new TaskItem { Title = "undated new", Created = Day(3) });
        list.Save(new TaskItem { Title = "due 10", Due = Day(10), Created = Day(4) });
        list.Save(new TaskItem { Title = "done old", IsDone = true, Created = Day(5) });
        list.Save(new TaskItem { Title = "done new", IsDone = true, Created = Day(6) });

        Assert.Equal(["due 10", "due 20", "undated new", "undated old"], list.ToDo.Select(t => t.Title));
        Assert.Equal(["done new", "done old"], list.Done.Select(t => t.Title));
    }

    [Fact]
    public void Every_Change_Is_Saved_And_Raised()
    {
        var list = new TaskList(new Storage(_folder));
        var changes = 0;
        list.Changed += (_, _) => changes++;
        var task = new TaskItem { Title = "one" };

        list.Save(task);
        Assert.Single(new Storage(_folder).LoadTasks());

        list.SetDone(task, true);
        Assert.True(new Storage(_folder).LoadTasks().Single().IsDone);

        task.Title = "one, changed";
        list.Save(task);
        Assert.Equal("one, changed", Assert.Single(new Storage(_folder).LoadTasks()).Title);

        list.Delete([task]);
        Assert.Empty(new Storage(_folder).LoadTasks());
        Assert.Equal(4, changes);
    }

    [Theory]
    [InlineData(-2, false, "overdue, ")]
    [InlineData(-2, true, "due ")]
    [InlineData(0, false, "due today")]
    [InlineData(1, false, "due tomorrow")]
    [InlineData(5, false, "due ")]
    public void The_Second_Line_Says_When_Its_Due(int days, bool done, string starts)
    {
        var now = new DateTimeOffset(2026, 12, 10, 15, 0, 0, TimeSpan.Zero);
        var task = new TaskItem { Due = now.Date.AddDays(days), IsDone = done };

        Assert.StartsWith(starts, TaskRow.DetailOf(task, now));
    }

    [Fact]
    public void Undated_The_Second_Line_Is_The_Notes_First_Line()
    {
        var now = DateTimeOffset.Now;
        Assert.Equal("milk", TaskRow.DetailOf(new TaskItem { Notes = "milk\neggs" }, now));
        Assert.Equal("", TaskRow.DetailOf(new TaskItem(), now));
    }
}
