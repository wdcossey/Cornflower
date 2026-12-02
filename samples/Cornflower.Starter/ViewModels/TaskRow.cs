using System.Globalization;
using Cornflower.Starter.Models;

namespace Cornflower.Starter.ViewModels;

/// <summary>One line of a list: a task's title, and under it when it's due or the start of its note.</summary>
public sealed class TaskRow(TaskItem task, MainViewModel owner)
{
    public TaskItem Item { get; } = task;

    public string Title => Item.Title;

    public string Detail => DetailOf(Item, DateTimeOffset.Now);

    /// <summary>What the hold menu's first item says.</summary>
    public string ToggleDoneText => Item.IsDone ? "mark as to do" : "mark as done";

    /// <summary>The hold menu's first item.</summary>
    public void ToggleDone() => owner.SetDone(Item, !Item.IsDone);

    /// <summary>The hold menu's second item.</summary>
    public Task Delete() => owner.DeleteAsync([this]);

    /// <summary>
    /// The second line: "due today", "due tomorrow", "overdue" or the day it's due; with no date, the note's first line.
    /// </summary>
    internal static string DetailOf(TaskItem task, DateTimeOffset now)
    {
        if (task.Due is not { } due)
            return task.Notes.Split('\n', 2)[0].Trim();

        var days = (due.Date - now.Date).Days;
        return days switch
        {
            < 0 when !task.IsDone => "overdue, " + Day(due),
            0 => "due today",
            1 => "due tomorrow",
            _ => "due " + Day(due),
        };
    }

    private static string Day(DateTimeOffset date) =>
        date.ToString(CultureInfo.CurrentCulture.DateTimeFormat.MonthDayPattern, CultureInfo.CurrentCulture).ToLower(CultureInfo.CurrentCulture);
}
