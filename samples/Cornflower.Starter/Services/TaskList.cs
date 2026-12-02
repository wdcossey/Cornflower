using Cornflower.Starter.Models;

namespace Cornflower.Starter.Services;

/// <summary>The app's tasks: read from storage as the app starts, and saved after every change.</summary>
public sealed class TaskList
{
    private readonly Storage _storage;
    private readonly List<TaskItem> _tasks;

    public TaskList(Storage storage)
    {
        _storage = storage;
        _tasks = storage.LoadTasks();
    }

    /// <summary>Raised after every change, for the lists to show it.</summary>
    public event EventHandler? Changed;

    /// <summary>What's still to do: the soonest due first, then those with no date, newest first.</summary>
    public IEnumerable<TaskItem> ToDo =>
        _tasks.Where(t => !t.IsDone)
            .OrderBy(t => t.Due is null)
            .ThenBy(t => t.Due)
            .ThenByDescending(t => t.Created);

    /// <summary>What's done, newest first.</summary>
    public IEnumerable<TaskItem> Done => _tasks.Where(t => t.IsDone).OrderByDescending(t => t.Created);

    /// <summary>Adds <paramref name="task"/>, or keeps the change made to it if it's already here.</summary>
    public void Save(TaskItem task)
    {
        if (!_tasks.Contains(task))
            _tasks.Add(task);
        Commit();
    }

    public void SetDone(TaskItem task, bool done)
    {
        task.IsDone = done;
        Commit();
    }

    public void Delete(IEnumerable<TaskItem> tasks)
    {
        foreach (var task in tasks.ToList())
            _tasks.Remove(task);
        Commit();
    }

    private void Commit()
    {
        _storage.SaveTasks(_tasks);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
