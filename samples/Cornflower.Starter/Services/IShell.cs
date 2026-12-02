using Cornflower.Starter.Models;

namespace Cornflower.Starter.Services;

/// <summary>
/// What the view models ask of the app's frame: to show a page, to go back, and to ask the user something. The view
/// models know no page; <see cref="Views.Shell"/> does, and a test can stand in for it.
/// </summary>
public interface IShell
{
    /// <summary>Shows the page for <paramref name="task"/>, or for a new task when it is null.</summary>
    void ShowTask(TaskItem? task);

    void ShowSettings();

    void ShowAbout();

    /// <summary>Goes back a page, as the phone's Back button does.</summary>
    void GoBack();

    /// <summary>Asks the user to confirm: true if they chose <paramref name="accept"/>.</summary>
    Task<bool> ConfirmAsync(string title, string message, string accept);
}
