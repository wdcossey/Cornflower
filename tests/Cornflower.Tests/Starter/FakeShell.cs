using Cornflower.Starter.Models;
using Cornflower.Starter.Services;

namespace Cornflower.Tests.Starter;

/// <summary>Stands in for the app's frame: records what the view models ask of it, and answers a confirmation.</summary>
internal sealed class FakeShell : IShell
{
    public List<string> Shown { get; } = [];

    public int Backs { get; private set; }

    /// <summary>What the user answers when asked to confirm.</summary>
    public bool Confirms { get; set; } = true;

    /// <summary>What the app asked to confirm, as "title|message|accept".</summary>
    public List<string> Asked { get; } = [];

    public void ShowTask(TaskItem? task) => Shown.Add(task is null ? "new task" : $"task {task.Title}");

    public void ShowSettings() => Shown.Add("settings");

    public void ShowAbout() => Shown.Add("about");

    public void GoBack() => Backs++;

    public Task<bool> ConfirmAsync(string title, string message, string accept)
    {
        Asked.Add($"{title}|{message}|{accept}");
        return Task.FromResult(Confirms);
    }
}
