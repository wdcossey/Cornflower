using System.Collections.ObjectModel;
using Cornflower.Starter.Models;
using Cornflower.Starter.Services;

namespace Cornflower.Starter.ViewModels;

/// <summary>The main page: the Pivot's two lists, "to do" and "done", and what its app bar does.</summary>
public sealed class MainViewModel : ObservableObject
{
    private readonly AppServices _services;
    private readonly IShell _shell;
    private bool _isSelecting;
    private int _selectedCount;
    private bool _following;

    public MainViewModel(AppServices services, IShell shell)
    {
        _services = services;
        _shell = shell;
        Start();
    }

    /// <summary>Follows the task list, from now: made, it does.</summary>
    public void Start()
    {
        if (_following)
            return;

        _following = true;
        _services.Tasks.Changed += OnTasksChanged;
        Refresh();
    }

    /// <summary>Stops following the task list, so it doesn't keep this page once the page's view is gone.</summary>
    public void Stop()
    {
        _following = false;
        _services.Tasks.Changed -= OnTasksChanged;
    }

    private void OnTasksChanged(object? sender, EventArgs e) => Refresh();

    public ObservableCollection<TaskRow> ToDo { get; } = [];

    public ObservableCollection<TaskRow> Done { get; } = [];

    public bool HasNothingToDo => ToDo.Count == 0;

    public bool HasNothingDone => Done.Count == 0;

    /// <summary>
    /// Whether the lists are in their check mode, picking tasks to delete. The Pivot is locked meanwhile, and Back
    /// leaves it, as on the phone.
    /// </summary>
    public bool IsSelecting
    {
        get => _isSelecting;
        set
        {
            if (SetProperty(ref _isSelecting, value))
                OnPropertyChanged(nameof(IsNotSelecting));
        }
    }

    public bool IsNotSelecting => !IsSelecting;

    /// <summary>How many tasks are checked: delete is on only with one or more.</summary>
    public int SelectedCount
    {
        get => _selectedCount;
        set
        {
            if (SetProperty(ref _selectedCount, value))
                OnPropertyChanged(nameof(CanDelete));
        }
    }

    public bool CanDelete => SelectedCount > 0;

    public void Add() => _shell.ShowTask(null);

    public void Open(TaskRow row) => _shell.ShowTask(row.Item);

    public void Select() => IsSelecting = true;

    public void StopSelecting() => IsSelecting = false;

    // The secondary commands are there in the check mode too: leave it first, so Back on the next page goes back.
    public void OpenSettings()
    {
        IsSelecting = false;
        _shell.ShowSettings();
    }

    public void OpenAbout()
    {
        IsSelecting = false;
        _shell.ShowAbout();
    }

    public void SetDone(TaskItem task, bool done) => _services.Tasks.SetDone(task, done);

    /// <summary>Deletes <paramref name="rows"/>, asking first if the settings say to; leaves the check mode.</summary>
    public async Task DeleteAsync(IReadOnlyCollection<TaskRow> rows)
    {
        if (rows.Count == 0)
            return;

        if (_services.Settings.ConfirmDelete)
        {
            var message = rows.Count == 1
                ? $"\"{rows.First().Title}\" will be deleted."
                : $"These {rows.Count} tasks will be deleted.";
            if (!await _shell.ConfirmAsync("delete?", message, "delete"))
                return;
        }

        IsSelecting = false;
        _services.Tasks.Delete(rows.Select(r => r.Item));
    }

    private void Refresh()
    {
        Fill(ToDo, _services.Tasks.ToDo);
        Fill(Done, _services.Tasks.Done);
        // The rows are new, so nothing is checked any more.
        SelectedCount = 0;
        OnPropertyChanged(nameof(HasNothingToDo));
        OnPropertyChanged(nameof(HasNothingDone));
    }

    private void Fill(ObservableCollection<TaskRow> rows, IEnumerable<TaskItem> tasks)
    {
        rows.Clear();
        foreach (var task in tasks)
            rows.Add(new TaskRow(task, this));
    }
}
