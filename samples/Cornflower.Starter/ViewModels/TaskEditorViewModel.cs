using Cornflower.Starter.Models;
using Cornflower.Starter.Services;

namespace Cornflower.Starter.ViewModels;

/// <summary>
/// The task page: a copy of a task to change, kept only when saved. Back leaves it unsaved, as Back cancels on the
/// phone.
/// </summary>
public sealed class TaskEditorViewModel : ObservableObject
{
    private readonly TaskItem? _task;
    private readonly AppServices _services;
    private readonly IShell _shell;
    private string _title;
    private string _notes;
    private bool _hasDue;
    private DateTimeOffset? _due;
    private bool _isDone;
    private bool _closed;

    /// <summary>For <paramref name="task"/>, or a new task when it is null.</summary>
    public TaskEditorViewModel(TaskItem? task, AppServices services, IShell shell)
    {
        _task = task;
        _services = services;
        _shell = shell;
        _title = task?.Title ?? "";
        _notes = task?.Notes ?? "";
        _hasDue = task?.Due is not null;
        _due = task?.Due ?? Today;
        _isDone = task?.IsDone ?? false;
    }

    private static DateTimeOffset Today => new(DateTime.Today);

    public bool IsNew => _task is null;

    public bool IsExisting => !IsNew;

    /// <summary>The page's title.</summary>
    public string PageTitle => IsNew ? "new task" : "edit task";

    public string Title
    {
        get => _title;
        set
        {
            if (SetProperty(ref _title, value))
                OnPropertyChanged(nameof(CanSave));
        }
    }

    public string Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value);
    }

    /// <summary>Whether it has a due date: the date picker shows only then.</summary>
    public bool HasDue
    {
        get => _hasDue;
        set => SetProperty(ref _hasDue, value);
    }

    public DateTimeOffset? Due
    {
        get => _due;
        set => SetProperty(ref _due, value);
    }

    public bool IsDone
    {
        get => _isDone;
        set => SetProperty(ref _isDone, value);
    }

    /// <summary>A task needs a title.</summary>
    public bool CanSave => !string.IsNullOrWhiteSpace(Title);

    /// <summary>Keeps the changes and goes back. Once: a second tap while the page turns away does nothing.</summary>
    public void Save()
    {
        if (!CanSave || _closed)
            return;

        _closed = true;

        var task = _task ?? new TaskItem();
        task.Title = Title.Trim();
        task.Notes = Notes.Trim();
        task.Due = HasDue ? Due?.Date is { } day ? new DateTimeOffset(day) : Today : null;
        task.IsDone = IsDone;
        _services.Tasks.Save(task);
        _shell.GoBack();
    }

    /// <summary>Deletes the task, asking first if the settings say to, and goes back.</summary>
    public async Task Delete()
    {
        if (_task is null || _closed)
            return;
        if (_services.Settings.ConfirmDelete &&
            !await _shell.ConfirmAsync("delete?", $"\"{_task.Title}\" will be deleted.", "delete"))
            return;
        if (_closed)
            return;

        _closed = true;
        _services.Tasks.Delete([_task]);
        _shell.GoBack();
    }
}
